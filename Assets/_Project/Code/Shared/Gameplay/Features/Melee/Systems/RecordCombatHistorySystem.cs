using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.Melee.Systems
{
    /// <summary>Снимает серверный кадр хитбоксов после перемещения текущего тика.</summary>
    public sealed class RecordCombatHistorySystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly ICombatHistory _history;
        private readonly DodgeDefinition _dodge;
        private readonly IGroup<GameEntity> _damageables;

        public RecordCombatHistorySystem(Contexts contexts, ICombatHistory history, CombatCatalog catalog)
        {
            _game = contexts.game;
            _history = history;
            _dodge = catalog.Definitions.Dodge;
            _damageables = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.Rotation, GameMatcher.CapsuleShape, GameMatcher.Health));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            _history.BeginTick(tick);

            List<GameEntity> entities = _damageables.GetEntities(_buffer);
            entities.Sort(_byNetworkId);

            foreach (GameEntity entity in entities)
                Record(entity, tick);
        }

        private void Record(GameEntity entity, uint tick)
        {
            _history.Record(new CombatHistoryPose
            {
                NetworkId = entity.networkId.Value,
                Position = entity.position.Value,
                Rotation = entity.rotation.Value,
                Radius = entity.capsuleShape.Radius,
                Height = entity.capsuleShape.Height,
                IsAlive = entity.isDead == false,
                IsInvulnerable = IsInvulnerable(entity, tick)
            });
        }

        private bool IsInvulnerable(GameEntity entity, uint tick)
        {
            bool isSpawnProtected = entity.hasSpawnProtectionUntilTick && tick < entity.spawnProtectionUntilTick.Value;

            return isSpawnProtected || HasDodgeIFrames(entity, tick);
        }

        private bool HasDodgeIFrames(GameEntity entity, uint tick)
        {
            if (entity.hasCombatActionState == false || entity.hasDodgeIFramesUntilTick == false)
                return false;

            CombatActionStateComponent action = entity.combatActionState;
            bool isDodging = action.ActionId == (ushort)CombatActionId.Dodge && action.PhaseIndex == (byte)CombatActionPhase.Dodge;

            if (isDodging == false)
                return false;

            uint firstIFrameTick = action.PhaseStartedAtTick + (uint)_dodge.IframeStartTick;

            return tick >= firstIFrameTick && tick < entity.dodgeIFramesUntilTick.Value;
        }
    }
}

using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Shared.Gameplay.Features.Melee.Systems
{
    /// <summary>Снимает серверный кадр hitbox-ов после перемещения текущего тика.</summary>
    public sealed class RecordCombatHistorySystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly ICombatHistory _history;
        private readonly DodgeDefinition _dodge;
        private readonly IGroup<GameEntity> _damageables;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public RecordCombatHistorySystem(Contexts contexts, ICombatHistory history, CombatCatalog catalog)
        {
            _game = contexts.game;
            _history = history;
            _dodge = catalog.Definitions.Dodge;
            _damageables = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.Rotation,
                GameMatcher.CapsuleShape,
                GameMatcher.Health));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            _history.BeginTick(tick);
            List<GameEntity> entities = _damageables.GetEntities(_buffer);
            entities.Sort(_byNetworkId);

            for (int index = 0; index < entities.Count; index++)
                Record(entities[index], tick);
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
            if (entity.hasSpawnProtectionUntilTick && tick < entity.spawnProtectionUntilTick.Value)
                return true;

            if (entity.hasCombatActionState == false || entity.hasDodgeIFramesUntilTick == false)
                return false;

            CombatActionStateComponent action = entity.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Dodge
                || action.PhaseIndex != (byte)CombatActionPhase.Dodge)
            {
                return false;
            }

            uint firstIFrameTick = action.PhaseStartedAtTick + (uint)_dodge.IframeStartTick;

            return tick >= firstIFrameTick && tick < entity.dodgeIFramesUntilTick.Value;
        }
    }
}

using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.Melee.Systems
{
    /// <summary>Создаёт авторитетные запросы урона для целей в активном секторе катаны.</summary>
    /// <remarks>
    /// Оба списка сортируются по NetworkId. Само попадание не зависит от порядка, но порядок
    /// создания request-entity влияет на дальнейший pipeline, поэтому он обязан совпадать при
    /// повторной симуляции. Запись попадания живёт отдельной сущностью: список целей не прячется
    /// в компоненте и active-фаза не может повторно ударить одну цель на следующем тике.
    /// </remarks>
    public sealed class CreateKatanaDamageRequestsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly IGroup<GameEntity> _attackers;
        private readonly IGroup<GameEntity> _targets;
        private readonly IGroup<GameEntity> _records;
        private readonly List<GameEntity> _attackerBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _recordBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public CreateKatanaDamageRequestsSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history = null)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _attackers = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CombatActionState).NoneOf(GameMatcher.Dead));
            _targets = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Health).NoneOf(GameMatcher.Dead));
            _records = _game.GetGroup(GameMatcher.AllOf(GameMatcher.MeleeHitRecord));
        }

        public void Execute()
        {
            List<GameEntity> attackers = _attackers.GetEntities(_attackerBuffer);

            if (attackers.Count == 0)
                return;

            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);

            if (targets.Count == 0)
                return;

            attackers.Sort(_byNetworkId);
            targets.Sort(_byNetworkId);
            _records.GetEntities(_recordBuffer);

            for (int attackerIndex = 0; attackerIndex < attackers.Count; attackerIndex++)
                CreateDamageRequests(attackers[attackerIndex], targets);
        }

        private void CreateDamageRequests(GameEntity attacker, List<GameEntity> targets)
        {
            CombatActionStateComponent actionState = attacker.combatActionState;

            if (actionState.ActionId != (ushort)CombatActionId.Katana
                || actionState.PhaseIndex != (byte)CombatActionPhase.Active)
            {
                return;
            }

            MeleeWeaponDefinition katana = _catalog.Definitions.MeleeWeaponById((ushort)CombatActionId.Katana);

            if (katana == null || actionState.ComboIndex >= katana.Actions.Count)
                return;

            CombatActionTiming action = katana.Actions[actionState.ComboIndex];

            if (action.HitShape == null)
                return;

            if (TryHistoricalAttackerPose(attacker, actionState, out CombatHistoryPose attackerPose) == false)
                return;

            CombatHitShape attackShape = action.HitShape.ToWorld(attackerPose.Position, actionState.LockedYaw);

            for (int targetIndex = 0; targetIndex < targets.Count; targetIndex++)
            {
                GameEntity target = targets[targetIndex];

                if (target.networkId.Value == attacker.networkId.Value
                    || WasAlreadyHit(attacker.networkId.Value, actionState.ActionInstanceId, target.networkId.Value))
                {
                    continue;
                }

                if (TryHistoricalTargetPose(target, actionState.ClaimedTick, out CombatHistoryPose targetPose) == false
                    || targetPose.IsAlive == false
                    || targetPose.IsInvulnerable)
                {
                    continue;
                }

                HitboxPose hitboxPose = TargetPoseOf(target.networkId.Value, targetPose);

                if (CombatHitQuery.TryHit(attackShape, hitboxPose, out CombatHitResult hit) == false)
                    continue;

                if (CombatHitQuery.HasVoxelVisibility(_world, attackShape, hit) == false)
                    continue;

                EmitHitEffects(attacker, target, action, hit, actionState);
                CreateHitRecord(attacker.networkId.Value, actionState.ActionInstanceId, target.networkId.Value);
            }
        }

        private bool TryHistoricalAttackerPose(GameEntity attacker, CombatActionStateComponent action, out CombatHistoryPose pose)
        {
            if (_history == null)
            {
                pose = new CombatHistoryPose { Position = attacker.position.Value, IsAlive = true };

                return true;
            }

            uint tick = (uint)_game.simulationTick.Value;

            if (_history.TryAcceptAction(tick, attacker.networkId.Value, action.ActionInstanceId, action.ClaimedTick, action.RequestId) == false)
            {
                pose = default(CombatHistoryPose);

                return false;
            }

            return _history.TryGetPose(action.ClaimedTick, attacker.networkId.Value, out pose);
        }

        private bool TryHistoricalTargetPose(GameEntity target, uint claimedTick, out CombatHistoryPose pose)
        {
            if (_history == null)
            {
                pose = new CombatHistoryPose
                {
                    NetworkId = target.networkId.Value,
                    Position = target.position.Value,
                    Radius = target.capsuleShape.Radius,
                    Height = target.capsuleShape.Height,
                    IsAlive = true
                };

                return true;
            }

            return _history.TryGetPose(claimedTick, target.networkId.Value, out pose);
        }

        private HitboxPose TargetPoseOf(uint networkId, CombatHistoryPose target)
        {
            _targetZones.Clear();
            _targetZones.Add(CombatHitShape.Capsule(
                target.Position,
                target.Radius,
                target.Height,
                0,
                1f));

            return new HitboxPose(networkId, _targetZones);
        }

        /// <summary>Отдаёт эффекты удара общему эмиттеру: сам удар про урон и статусы не знает.</summary>
        private void EmitHitEffects(
            GameEntity attacker,
            GameEntity target,
            CombatActionTiming action,
            CombatHitResult hit,
            CombatActionStateComponent actionState)
        {
            CombatEffectContext context = new CombatEffectContext(
                attacker.networkId.Value,
                CombatSourceKind.Action,
                actionState.ActionId,
                CombatEffectEmitter.NextBatchId(_game),
                actionState.ClaimedTick,
                hit.DamageMultiplier,
                attacker.position.Value,
                Unity.Mathematics.math.mul(
                    Unity.Mathematics.quaternion.RotateY(actionState.LockedYaw),
                    new Unity.Mathematics.float3(0f, 0f, 1f)),
                true);

            CombatEffectEmitter.Emit(_game, action.Effects, context, target.networkId.Value);
        }

        private bool WasAlreadyHit(uint sourceNetworkId, uint actionInstanceId, uint targetNetworkId)
        {
            for (int i = 0; i < _recordBuffer.Count; i++)
            {
                MeleeHitRecordComponent record = _recordBuffer[i].meleeHitRecord;

                if (record.SourceNetworkId == sourceNetworkId
                    && record.ActionInstanceId == actionInstanceId
                    && record.TargetNetworkId == targetNetworkId)
                {
                    return true;
                }
            }

            return false;
        }

        private void CreateHitRecord(uint sourceNetworkId, uint actionInstanceId, uint targetNetworkId)
        {
            GameEntity record = _game.CreateEntity();
            record.AddMeleeHitRecord(sourceNetworkId, actionInstanceId, targetNetworkId);
            _recordBuffer.Add(record);
        }
    }
}

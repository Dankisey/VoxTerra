using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using Entitas;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class ApplyDamageSystem : IExecuteSystem
    {
        private const uint NO_SOURCE = 0u;
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _damage;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _inReleaseOrder;
        private readonly CombatDamage _combatDamage;
        private readonly CombatInvisibility _combatInvisibility;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly CombatModeRules _combatModeRules;

        public ApplyDamageSystem(Contexts contexts, CombatCatalog catalog,
            CombatDamage combatDamageDependency,
            CombatInvisibility combatInvisibilityDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            LivingEntityFinder livingEntityFinderDependency,
            CombatModeRules combatModeRules
        )
        {
            _combatModeRules = combatModeRules;
            _inReleaseOrder = CompareRequests;
            _combatDamage = combatDamageDependency;
            _combatInvisibility = combatInvisibilityDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
            _catalog = catalog;
            _damage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageAllowed).NoneOf(GameMatcher.DamageApplied));
        }

        public void Execute()
        {
            List<GameEntity> damage = _damage.GetEntities(_buffer);
            damage.Sort(_inReleaseOrder);

            foreach (GameEntity entity in damage)
                ApplyIfTargetAlive(entity);
        }

        private void ApplyIfTargetAlive(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            bool canBeDamaged = _livingEntityFinder.IsLiving(target) && target.hasHealth;

            if (canBeDamaged == false)
                return;

            float current = math.max(0f, target.health.Current);

            if (current <= 0f)
                return;

            GameEntity source = SourceOf(request);
            float fullAmount = _combatDamage.FullAmount(request.Amount, source, target);
            float applied = math.min(current, fullAmount);
            uint tick = (uint)_game.simulationTick.Value;

            target.ReplaceHealth(current - applied, target.health.Max);
            target.ReplaceLastDamagedTick(tick);
            ExtendCombatMode(target, source, request, tick);
            RevealBothSides(target, source, request);
            EndAttackerInvulnerability(source, request);
            entity.AddDamageApplied(applied, fullAmount);
        }

        private int CompareRequests(GameEntity left, GameEntity right)
        {
            DamageRequestComponent leftRequest = left.damageRequest;
            DamageRequestComponent rightRequest = right.damageRequest;
            int byBatch = leftRequest.EffectBatchId.CompareTo(rightRequest.EffectBatchId);

            if (byBatch != 0)
                return byBatch;

            int byTarget = leftRequest.TargetNetworkId.CompareTo(rightRequest.TargetNetworkId);

            if (byTarget != 0)
                return byTarget;

            int byEffect = leftRequest.EffectId.CompareTo(rightRequest.EffectId);

            return byEffect != 0 ? byEffect : leftRequest.DamageTypeId.CompareTo(rightRequest.DamageTypeId);
        }

        private GameEntity SourceOf(DamageRequestComponent request)
        {
            return request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);
        }

        private void RevealBothSides(GameEntity target, GameEntity source, DamageRequestComponent request)
        {
            if (request.IsIndirect)
                return;

            _combatInvisibility.Reveal(target, _catalog.Definitions);

            if (request.SourceNetworkId != NO_SOURCE)
                _combatInvisibility.Reveal(source, _catalog.Definitions);
        }

        private void EndAttackerInvulnerability(GameEntity source, DamageRequestComponent request)
        {
            bool isDealtByHand = request.IsIndirect == false;

            if (isDealtByHand && source != null)
                _combatInvulnerability.BreakByAttacking(source, _catalog.Definitions);
        }

        private void ExtendCombatMode(GameEntity target, GameEntity source, DamageRequestComponent request, uint tick)
        {
            if (target.hasCombatModeUntilTick == false || request.IsIndirect)
                return;

            bool canJudgeDirection = source != null && source.isEnabled && source.hasPosition && target.hasPosition && target.hasVelocity;
            bool shouldExtend = canJudgeDirection == false
                || _combatModeRules.ShouldExtendFromDamage(target.position.Value, source.position.Value, target.velocity.Value);

            if (shouldExtend == false)
                return;

            uint extendedUntilTick = _combatModeRules.ExtendedUntil(target.combatModeUntilTick.Value, tick, CombatModeRules.ACTION_DURATION_TICKS);
            target.ReplaceCombatModeUntilTick(extendedUntilTick);
        }
    }
}

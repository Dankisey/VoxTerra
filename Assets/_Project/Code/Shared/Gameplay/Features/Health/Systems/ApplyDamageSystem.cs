using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Списывает прошедший фильтры урон и оставляет однотиковый <c>DamageApplied</c>.</summary>
    /// <remarks>
    /// Множители урона обоих сторон перемножаются здесь, в самом конце: отменённый фильтром урон
    /// ничего не пересчитывает. В <c>DamageApplied</c> лежат два числа — списанное здоровье
    /// и полная сила удара для цифры над целью; на добивании они расходятся.
    ///
    /// Списанное режется остатком здоровья, поэтому при нескольких ударах по одной цели важен порядок:
    /// от него зависят добивание и вампиризм. Запросы идут по номеру пачки эффектов — это порядок
    /// выпуска, — а не по порядку создания сущностей, который у Entitas не гарантирован.
    /// </remarks>
    public sealed class ApplyDamageSystem : IExecuteSystem
    {
        private const uint NO_SOURCE = 0u;
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _damage;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _inReleaseOrder = CompareRequests;

        public ApplyDamageSystem(Contexts contexts, CombatCatalog catalog)
        {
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
            bool canBeDamaged = LivingEntityFinder.IsLiving(target) && target.hasHealth;

            if (canBeDamaged == false)
                return;

            float current = math.max(0f, target.health.Current);

            if (current <= 0f)
                return;

            GameEntity source = SourceOf(request);
            float fullAmount = CombatDamage.FullAmount(request.Amount, source, target);
            float applied = math.min(current, fullAmount);
            uint tick = (uint)_game.simulationTick.Value;

            target.ReplaceHealth(current - applied, target.health.Max);
            target.ReplaceLastDamagedTick(tick);
            ExtendCombatMode(target, source, request, tick);
            RevealBothSides(target, source, request);
            EndAttackerInvulnerability(source, request);
            entity.AddDamageApplied(applied, fullAmount);
        }

        /// <remarks>
        /// Внутри пачки — по цели и эффекту: так один набор эффектов бьёт несколько целей или одну цель
        /// несколькими эффектами. Запросы, равные по всем ключам, дают одинаковое списание.
        /// </remarks>
        private static int CompareRequests(GameEntity left, GameEntity right)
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

        /// <remarks>
        /// Снимается здесь, потому что только здесь известно, что урон случился. Обе стороны:
        /// спрятавшийся выдаёт себя и ударив, и получив удар — статусы невидимости снимаются
        /// целиком. Непрямой урон (ловушка, горение) не выдаёт никого — бьющего в этот момент нет.
        /// </remarks>
        private void RevealBothSides(GameEntity target, GameEntity source, DamageRequestComponent request)
        {
            if (request.IsIndirect)
                return;

            CombatInvisibility.Reveal(target, _catalog.Definitions);

            if (request.SourceNetworkId != NO_SOURCE)
                CombatInvisibility.Reveal(source, _catalog.Definitions);
        }

        /// <remarks>
        /// Дым прячет и защищает, но бить из-под защиты не даёт: ударивший теряет такую неуязвимость
        /// так же, как невидимость. Защита появления и кадры рывка ударом не ломаются — это поле
        /// их длящегося эффекта. Непрямой урон её не снимает — бьющего в этот момент нет.
        /// </remarks>
        private void EndAttackerInvulnerability(GameEntity source, DamageRequestComponent request)
        {
            bool isDealtByHand = request.IsIndirect == false;

            if (isDealtByHand && source != null)
                CombatInvulnerability.BreakByAttacking(source, _catalog.Definitions);
        }

        /// <remarks>
        /// Непрямой урон — утопление, ловушка, горение — боя не начинает: бьющего в этот момент нет,
        /// и пловец без воздуха иначе доставал бы оружие.
        /// </remarks>
        private static void ExtendCombatMode(GameEntity target, GameEntity source, DamageRequestComponent request, uint tick)
        {
            if (target.hasCombatModeUntilTick == false || request.IsIndirect)
                return;

            bool canJudgeDirection = source != null && source.isEnabled && source.hasPosition && target.hasPosition && target.hasVelocity;
            bool shouldExtend = canJudgeDirection == false
                || CombatModeRules.ShouldExtendFromDamage(target.position.Value, source.position.Value, target.velocity.Value);

            if (shouldExtend == false)
                return;

            uint extendedUntilTick = CombatModeRules.ExtendedUntil(target.combatModeUntilTick.Value, tick, CombatModeRules.ACTION_DURATION_TICKS);
            target.ReplaceCombatModeUntilTick(extendedUntilTick);
        }
    }
}

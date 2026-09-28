using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using CombatModeRules = _Project.Code.Shared.Combat.CombatMode;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Списывает прошедший фильтры урон и оставляет однотиковый <c>DamageApplied</c>.</summary>
    /// <remarks>
    /// Множители урона обоих сторон перемножаются здесь, в самом конце: отменённый фильтром урон
    /// ничего не пересчитывает. В <c>DamageApplied</c> лежат два числа — списанное здоровье
    /// и полная сила удара для цифры над целью; на добивании они расходятся.
    /// </remarks>
    public sealed class ApplyDamageSystem : IteratingSystem
    {
        private const uint NO_SOURCE = 0u;
        private const uint NOT_PROTECTED = 0u;

        private readonly GameContext _game;

        public ApplyDamageSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageAllowed).NoneOf(GameMatcher.DamageApplied))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            bool canBeDamaged = target != null && target.isEnabled && target.hasHealth && target.isDead == false;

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
            ExtendCombatMode(target, source, tick);
            RevealBothSides(target, source, request);
            EndAttackerEffectInvulnerability(source, request);
            entity.AddDamageApplied(applied, fullAmount);
        }

        private GameEntity SourceOf(DamageRequestComponent request)
        {
            return request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);
        }

        /// <remarks>
        /// Снимается здесь, потому что только здесь известно, что урон случился. Обе стороны:
        /// спрятавшийся выдаёт себя и ударив, и получив удар. Непрямой урон (ловушка, горение)
        /// не выдаёт никого — бьющего в этот момент нет.
        /// </remarks>
        private static void RevealBothSides(GameEntity target, GameEntity source, DamageRequestComponent request)
        {
            if (request.IsIndirect)
                return;

            CombatInvisibility.Reveal(target);

            if (request.SourceNetworkId != NO_SOURCE)
                CombatInvisibility.Reveal(source);
        }

        /// <remarks>
        /// Дым прячет и защищает, но бить из-под защиты не даёт: ударивший теряет неуязвимость
        /// от эффекта так же, как невидимость. Защита появления и кадры рывка лежат в своих полях
        /// и остаются. Непрямой урон её не снимает — бьющего в этот момент нет.
        /// </remarks>
        private static void EndAttackerEffectInvulnerability(GameEntity source, DamageRequestComponent request)
        {
            bool isDealtByHand = request.IsIndirect == false;
            bool isProtectedByEffect = source != null
                && source.isEnabled
                && source.hasEffectInvulnerabilityUntilTick
                && source.effectInvulnerabilityUntilTick.Value != NOT_PROTECTED;

            if (isDealtByHand && isProtectedByEffect)
                source.ReplaceEffectInvulnerabilityUntilTick(NOT_PROTECTED);
        }

        private static void ExtendCombatMode(GameEntity target, GameEntity source, uint tick)
        {
            if (target.hasCombatModeUntilTick == false)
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

using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using CombatModeRules = _Project.Code.Shared.Combat.CombatMode;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Списывает прошедший фильтры урон и оставляет однотиковый applied event.</summary>
    public sealed class ApplyDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyDamageSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageAllowed)
                .NoneOf(GameMatcher.DamageApplied))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasHealth == false || target.isDead)
                return;

            float current = math.max(0f, target.health.Current);

            if (current <= 0f)
                return;

            float applied = math.min(current, request.Amount);
            target.ReplaceHealth(current - applied, target.health.Max);
            target.ReplaceLastDamagedTick((uint)_game.simulationTick.Value);
            ExtendCombatMode(target, request.SourceNetworkId);
            entity.AddDamageApplied(applied);
        }

        private void ExtendCombatMode(GameEntity target, uint sourceNetworkId)
        {
            if (target.hasCombatModeUntilTick == false)
                return;

            bool shouldExtend = true;
            GameEntity source = sourceNetworkId == 0u ? null : _game.GetEntityWithNetworkId(sourceNetworkId);

            if (source != null && source.isEnabled && source.hasPosition && target.hasPosition && target.hasVelocity)
            {
                shouldExtend = CombatModeRules.ShouldExtendFromDamage(
                    target.position.Value,
                    source.position.Value,
                    target.velocity.Value);
            }

            if (shouldExtend)
            {
                target.ReplaceCombatModeUntilTick(CombatModeRules.ExtendedUntil(
                    target.combatModeUntilTick.Value,
                    (uint)_game.simulationTick.Value,
                    CombatModeRules.ACTION_DURATION_TICKS));
            }
        }
    }
}

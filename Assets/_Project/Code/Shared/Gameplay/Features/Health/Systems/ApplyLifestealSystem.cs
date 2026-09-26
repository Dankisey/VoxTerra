using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Возвращает источнику долю нанесённого урона, пока открыто его окно.</summary>
    /// <remarks>Чем нанесён урон, неважно — поэтому работает и у залпа стрел, долетающих позже.</remarks>
    public sealed class ApplyLifestealSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyLifestealSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            GameEntity source = LivingEntityFinder.Find(_game, entity.damageRequest.SourceNetworkId);
            bool hasOpenWindow = source != null && source.hasLifesteal && (uint)_game.simulationTick.Value <= source.lifesteal.ExpiresAtTick;
            bool canBeHealed = hasOpenWindow && source.hasHealth && source.health.Current > 0f;

            if (canBeHealed == false)
                return;

            float healed = entity.damageApplied.Amount * source.lifesteal.Fraction;

            if (healed <= 0f)
                return;

            HealthComponent health = source.health;
            float restored = math.min(health.Max, health.Current + healed);

            source.ReplaceHealth(restored, health.Max);
        }
    }
}

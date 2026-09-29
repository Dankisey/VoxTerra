using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Возвращает источнику долю нанесённого урона, пока на нём висит статус вампиризма.</summary>
    /// <remarks>Чем нанесён урон, неважно — поэтому работает и у залпа стрел, долетающих позже.</remarks>
    public sealed class ApplyLifestealSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public ApplyLifestealSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied))
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            GameEntity source = LivingEntityFinder.Find(_game, entity.damageRequest.SourceNetworkId);
            bool canBeHealed = source != null && source.hasHealth && source.health.Current > 0f;

            if (canBeHealed == false)
                return;

            float fraction = CombatLifesteal.FractionOf(source, _catalog.Definitions);
            float healed = entity.damageApplied.Amount * fraction;

            if (healed <= 0f)
                return;

            HealthComponent health = source.health;
            float restored = math.min(health.Max, health.Current + healed);

            source.ReplaceHealth(restored, health.Max);
        }
    }
}

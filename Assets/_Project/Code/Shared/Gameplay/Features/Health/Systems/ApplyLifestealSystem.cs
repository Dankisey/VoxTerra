using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class ApplyLifestealSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly CombatLifesteal _combatLifesteal;
        private readonly LivingEntityFinder _livingEntityFinder;

        public ApplyLifestealSystem(Contexts contexts, CombatCatalog catalog,
            CombatLifesteal combatLifestealDependency,
            LivingEntityFinder livingEntityFinderDependency
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageApplied))
        {
            _combatLifesteal = combatLifestealDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            GameEntity source = _livingEntityFinder.Find(_game, entity.damageRequest.SourceNetworkId);
            bool canBeHealed = source != null && source.hasHealth && source.health.Current > 0f;

            if (canBeHealed == false)
                return;

            float fraction = _combatLifesteal.FractionOf(source, _catalog.Definitions);
            float healed = entity.damageApplied.Amount * fraction;

            if (healed <= 0f)
                return;

            HealthComponent health = source.health;
            float restored = math.min(health.Max, health.Current + healed);

            source.ReplaceHealth(restored, health.Max);
        }
    }
}

using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class FilterInvulnerableDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly CombatInvulnerability _combatInvulnerability;

        public FilterInvulnerableDamageSystem(Contexts contexts, CombatCatalog catalog, CombatInvulnerability combatInvulnerabilityDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted)
                .NoneOf(GameMatcher.DamageParried)
            )
        {
            _combatInvulnerability = combatInvulnerabilityDependency;
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            if (entity.isDamageHistoricalStateValidated)
            {
                entity.isDamageAllowed = true;

                return;
            }

            GameEntity target = _game.GetEntityWithNetworkId(entity.damageRequest.TargetNetworkId);

            if (target == null || target.isEnabled == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            bool isInvulnerable = _combatInvulnerability.IsInvulnerable(target, _catalog.Definitions, tick);

            if (isInvulnerable == false)
                entity.isDamageAllowed = true;
        }
    }
}

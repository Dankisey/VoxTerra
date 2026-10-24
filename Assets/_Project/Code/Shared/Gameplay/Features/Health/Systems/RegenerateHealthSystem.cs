using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class RegenerateHealthSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly HealthDefinition _health;
        private readonly CombatModeRules _combatModeRules;

        public RegenerateHealthSystem(Contexts contexts, CombatCatalog catalog, CombatModeRules combatModeRulesDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Health, GameMatcher.LastDamagedTick, GameMatcher.CombatModeUntilTick).NoneOf(GameMatcher.Dead))
        {
            _combatModeRules = combatModeRulesDependency;
            _game = contexts.game;
            _health = catalog.Definitions.Health;
        }

        protected override void Execute(GameEntity entity)
        {
            if (entity.health.Current >= entity.health.Max)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            bool isStillHurting = tick < entity.lastDamagedTick.Value + (uint)_health.RegenDelayTicks;
            bool isInCombat = _combatModeRules.IsActive(entity.combatModeUntilTick.Value, tick);

            if (isStillHurting || isInCombat)
                return;

            float regenerated = math.min(entity.health.Max, entity.health.Current + _health.RegenPerTick);
            entity.ReplaceHealth(regenerated, entity.health.Max);
        }
    }
}

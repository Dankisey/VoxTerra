using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class MarkDeadSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly HealthDefinition _health;
        private readonly CombatActionStateMachine _combatActionStateMachine;

        public MarkDeadSystem(Contexts contexts, CombatCatalog catalog, CombatActionStateMachine combatActionStateMachine)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Health).NoneOf(GameMatcher.Dead))
        {
            _combatActionStateMachine = combatActionStateMachine;
            _game = contexts.game;
            _health = catalog.Definitions.Health;
        }

        protected override void Execute(GameEntity entity)
        {
            if (entity.health.Current > 0f)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            uint respawnAtTick = tick + (uint)_health.RespawnTicks;

            entity.ReplaceHealth(0f, entity.health.Max);
            entity.isDead = true;
            entity.ReplaceDeathTick(tick);
            entity.ReplaceRespawnAtTick(respawnAtTick);
            StopMoving(entity);
            CancelCombat(entity, tick);
        }

        private void StopMoving(GameEntity entity)
        {
            if (entity.hasVelocity)
                entity.ReplaceVelocity(float3.zero);

            if (entity.hasDirection)
                entity.ReplaceDirection(float3.zero);
        }

        private void CancelCombat(GameEntity entity, uint tick)
        {
            if (entity.hasCombatActionState)
                entity.ReplaceCombatActionState(_combatActionStateMachine.Died(entity.combatActionState.Value, tick));

            if (entity.hasCombatInputBuffer)
                entity.ReplaceCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
        }
    }
}

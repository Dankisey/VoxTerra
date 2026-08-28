using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Переводит сущность с нулевым здоровьем в единственное состояние смерти.</summary>
    public sealed class MarkDeadSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly HealthDefinition _health;

        public MarkDeadSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Health).NoneOf(GameMatcher.Dead))
        {
            _game = contexts.game;
            _health = catalog.Definitions.Health;
        }

        protected override void Execute(GameEntity entity)
        {
            if (entity.health.Current > 0f)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            entity.ReplaceHealth(0f, entity.health.Max);
            entity.isDead = true;

            if (entity.hasDeathTick)
                entity.ReplaceDeathTick(tick);
            else
                entity.AddDeathTick(tick);

            if (entity.hasRespawnAtTick)
                entity.ReplaceRespawnAtTick(tick + (uint)_health.RespawnTicks);
            else
                entity.AddRespawnAtTick(tick + (uint)_health.RespawnTicks);

            if (entity.hasVelocity)
                entity.ReplaceVelocity(float3.zero);

            if (entity.hasDirection)
                entity.ReplaceDirection(float3.zero);

            if (entity.hasCombatActionState)
            {
                entity.ReplaceCombatActionState(
                    (ushort)CombatActionId.None,
                    (byte)CombatActionPhase.Dead,
                    tick,
                    0u,
                    0u,
                    entity.combatActionState.ActionInstanceId,
                    0,
                    0f,
                    0u,
                    0);
            }

            if (entity.hasCombatInputBuffer)
                entity.ReplaceCombatInputBuffer(0u, PlayerInputButtons.None, 0f);

            if (entity.hasDodgeIFramesUntilTick)
                entity.ReplaceDodgeIFramesUntilTick(0u);
        }
    }
}

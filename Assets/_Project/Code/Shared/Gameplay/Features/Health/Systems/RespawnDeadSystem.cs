using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Возвращает умершего игрока на его серверную точку появления.</summary>
    public sealed class RespawnDeadSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly HealthDefinition _health;
        private readonly DodgeDefinition _dodge;

        public RespawnDeadSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Dead, GameMatcher.Health, GameMatcher.RespawnAtTick, GameMatcher.SpawnPosition))
        {
            _game = contexts.game;
            _health = catalog.Definitions.Health;
            _dodge = catalog.Definitions.Dodge;
        }

        protected override void Execute(GameEntity entity)
        {
            uint tick = (uint)_game.simulationTick.Value;

            if (tick < entity.respawnAtTick.Value)
                return;

            entity.ReplaceHealth(entity.health.Max, entity.health.Max);
            ReturnToSpawn(entity);
            ResetCombat(entity);
            RestoreStamina(entity);

            uint spawnProtectionUntilTick = tick + (uint)_health.SpawnProtectionTicks;
            entity.ReplaceSpawnProtectionUntilTick(spawnProtectionUntilTick);
            entity.ReplaceRespawnAtTick(0u);
            entity.isDead = false;
        }

        private static void ReturnToSpawn(GameEntity entity)
        {
            entity.ReplacePosition(entity.spawnPosition.Value);
            entity.ReplaceRotation(quaternion.identity);

            if (entity.hasBodyYaw)
                entity.ReplaceBodyYaw(0f);

            if (entity.hasVelocity)
                entity.ReplaceVelocity(float3.zero);

            if (entity.hasDirection)
                entity.ReplaceDirection(float3.zero);
        }

        private static void ResetCombat(GameEntity entity)
        {
            if (entity.hasCombatModeUntilTick)
                entity.ReplaceCombatModeUntilTick(0u);

            if (entity.hasCombatActionState)
            {
                uint actionInstanceId = entity.combatActionState.ActionInstanceId;
                entity.ReplaceCombatActionState((ushort)CombatActionId.None, (byte)CombatActionPhase.Neutral, 0u, 0u, 0u, actionInstanceId, 0, 0f, 0u, 0);
            }

            if (entity.hasCombatInputBuffer)
                entity.ReplaceCombatInputBuffer(0u, PlayerInputButtons.None, 0f);

            if (entity.hasDodgeIFramesUntilTick)
                entity.ReplaceDodgeIFramesUntilTick(0u);
        }

        private void RestoreStamina(GameEntity entity)
        {
            if (entity.hasStamina)
                entity.ReplaceStamina(_dodge.StaminaMax);

            if (entity.hasStaminaRegenBlockedUntilTick)
                entity.ReplaceStaminaRegenBlockedUntilTick(0u);
        }
    }
}

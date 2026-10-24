using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class RespawnDeadSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly HealthDefinition _health;
        private readonly DodgeDefinition _dodge;
        private readonly SpawnProtectionGiver _spawnProtectionGiver;
        private readonly CombatActionStateMachine _combatActionStateMachine;

        public RespawnDeadSystem(Contexts contexts, CombatCatalog catalog,
            SpawnProtectionGiver spawnProtectionGiverDependency,
            CombatActionStateMachine combatActionStateMachine
        )
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.Dead, GameMatcher.Health, GameMatcher.RespawnAtTick, GameMatcher.SpawnPosition))
        {
            _combatActionStateMachine = combatActionStateMachine;
            _spawnProtectionGiver = spawnProtectionGiverDependency;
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
            entity.ReplaceRespawnAtTick(0u);
            entity.isDead = false;
            _spawnProtectionGiver.Give(entity, _health, tick);
        }

        private void ReturnToSpawn(GameEntity entity)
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

        private void ResetCombat(GameEntity entity)
        {
            if (entity.hasCombatModeUntilTick)
                entity.ReplaceCombatModeUntilTick(0u);

            if (entity.hasCombatActionState)
                entity.ReplaceCombatActionState(_combatActionStateMachine.Ended(entity.combatActionState.Value));

            if (entity.hasCombatInputBuffer)
                entity.ReplaceCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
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

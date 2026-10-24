using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Input;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.PlayerSimulation
{
    public sealed class PlayerStartingStateWriter
    {
        private readonly CombatCatalogData _definitions;
        private readonly AbilityRules _abilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MovementStep _movementStep;

        public PlayerStartingStateWriter(CombatCatalogData definitions,
            AbilityRules abilityRulesDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            MovementStep movementStep
        )
        {
            _movementStep = movementStep;
            _abilityRules = abilityRulesDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _definitions = definitions;
        }

        public void Write(GameEntity entity, float3 position, quaternion rotation)
        {
            WriteStartingMovement(entity, position, rotation);
            AddMissingCombatState(entity);
            AddMissingVitals(entity, position);
            AddMissingStats(entity);
            AddMissingAbilities(entity);
        }

        private void WriteStartingMovement(GameEntity entity, float3 position, quaternion rotation)
        {
            entity.ReplacePosition(position);
            entity.ReplaceRotation(rotation);
            entity.ReplaceBodyYaw(_movementStep.YawOf(rotation));
            entity.ReplaceVelocity(float3.zero);
            entity.ReplaceDirection(float3.zero);
            entity.ReplaceInput(default(InputCommand));
            entity.ReplacePendingImpulse(float3.zero);
            entity.isGrounded = false;
            entity.isPredictedMovement = true;

            if (entity.hasClimb == false)
                entity.AddClimb(default(ClimbState));

            if (entity.hasGlide == false)
                entity.AddGlide(default(GlideState));
        }

        private void AddMissingCombatState(GameEntity entity)
        {
            if (entity.hasCombatModeUntilTick == false)
                entity.AddCombatModeUntilTick(0u);

            if (entity.hasEquippedWeaponId == false)
                entity.AddEquippedWeaponId((ushort)CombatActionId.Katana);

            if (entity.hasCombatActionState == false)
                entity.AddCombatActionState(_combatActionStateMachine.Idle);

            if (entity.hasCombatInputBuffer == false)
                entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);

            if (entity.hasStamina == false)
                entity.AddStamina(_definitions.Dodge.StaminaMax);

            if (entity.hasStaminaRegenBlockedUntilTick == false)
                entity.AddStaminaRegenBlockedUntilTick(0u);
        }

        private void AddMissingVitals(GameEntity entity, float3 position)
        {
            HealthDefinition health = _definitions.Health;

            if (entity.hasHealth == false)
                entity.AddHealth(health.MaxHealth, health.MaxHealth);

            if (entity.hasLastDamagedTick == false)
                entity.AddLastDamagedTick(0u);

            if (entity.hasDeathTick == false)
                entity.AddDeathTick(0u);

            if (entity.hasRespawnAtTick == false)
                entity.AddRespawnAtTick(0u);

            if (entity.hasSpawnPosition == false)
                entity.AddSpawnPosition(position);
        }

        private void AddMissingStats(GameEntity entity)
        {
            CombatStatBuffer stats = entity.combatStats.Value;

            if (entity.hasCombatStatuses == false)
                entity.AddCombatStatuses(default(CombatStatusBuffer));

            if (entity.hasMoveSpeed == false)
                entity.AddMoveSpeed(stats.ValueOf(CombatStatKind.MoveSpeed));

            if (entity.hasSwimSpeedShare == false)
                entity.AddSwimSpeedShare(stats.MultiplierOf(CombatStatKind.SwimSpeedShare));
        }

        private void AddMissingAbilities(GameEntity entity)
        {
            if (entity.hasAbilityCooldowns == false)
                entity.AddAbilityCooldowns(0u, 0u, 0u);

            if (entity.hasAbilityCharges)
                return;

            AbilityLoadoutComponent loadout = entity.abilityLoadout;
            AbilitySlots slots = new AbilitySlots(_definitions, loadout.AbilityOneId, loadout.AbilityTwoId, loadout.AbilityThreeId);

            entity.AddAbilityCharges(
                _abilityRules.FullChargesOf(slots, 0),
                _abilityRules.FullChargesOf(slots, 1),
                _abilityRules.FullChargesOf(slots, 2)
            );
        }
    }
}

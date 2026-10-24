using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Dodge;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Stats;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Prediction
{
    public static class PlayerEntityStateCopier
    {
        private const uint NO_TARGET = 0u;

        public static PlayerSimulationState Read(GameEntity entity)
        {
            return new PlayerSimulationState
            {
                Movement = MovementOf(entity),
                Stats = StatsOf(entity),
                Climb = ClimbOf(entity),
                Glide = GlideOf(entity),
                CombatModeUntilTick = entity.combatModeUntilTick.Value,
                Combat = CombatOf(entity),
                Stamina = StaminaOf(entity),
                Health = HealthOf(entity),
                Abilities = AbilitiesOf(entity)
            };
        }

        public static void Write(GameEntity entity, PlayerSimulationState state)
        {
            WriteMovement(entity, state.Movement);
            WriteStats(entity, state.Stats);
            entity.ReplaceClimb(state.Climb);
            entity.ReplaceGlide(state.Glide);
            entity.ReplaceCombatModeUntilTick(state.CombatModeUntilTick);
            WriteCombat(entity, state.Combat);
            WriteStamina(entity, state.Stamina);
            WriteHealth(entity, state.Health);
            WriteAbilities(entity, state.Abilities);
        }

        public static int[] WrittenComponentIndices()
        {
            GameContext scratch = new GameContext();
            GameEntity entity = scratch.CreateEntity();
            PlayerSimulationState everythingSet = new PlayerSimulationState
            {
                Movement = new MovementState { IsGrounded = true, IsSwimming = true, StepUpDirection = math.forward() },
                Health = new HealthState { IsDead = true }
            };

            Write(entity, everythingSet);
            int[] indices = entity.GetComponentIndices();
            entity.Destroy();

            return indices;
        }

        private static MovementState MovementOf(GameEntity entity)
        {
            return new MovementState
            {
                Position = entity.position.Value,
                Velocity = entity.velocity.Value,
                Direction = entity.direction.Value,
                Rotation = entity.rotation.Value,
                Yaw = entity.bodyYaw.Value,
                IsGrounded = entity.isGrounded,
                IsSwimming = entity.isSwimming,
                StepUpDirection = StepUpDirectionOf(entity),
                IsJumpRequested = false,
                PendingImpulse = entity.pendingImpulse.Value
            };
        }

        private static void WriteMovement(GameEntity entity, MovementState movement)
        {
            entity.ReplacePosition(movement.Position);
            entity.ReplaceVelocity(movement.Velocity);
            entity.ReplaceDirection(movement.Direction);
            entity.ReplaceRotation(movement.Rotation);
            entity.ReplaceBodyYaw(movement.Yaw);
            entity.isGrounded = movement.IsGrounded;
            entity.isSwimming = movement.IsSwimming;
            WriteStepUp(entity, movement);
            entity.ReplacePendingImpulse(movement.PendingImpulse);
        }

        private static float3 StepUpDirectionOf(GameEntity entity)
        {
            return entity.hasSteppingUp ? entity.steppingUp.Direction : float3.zero;
        }

        private static void WriteStepUp(GameEntity entity, MovementState movement)
        {
            if (movement.IsSteppingUp)
            {
                entity.ReplaceSteppingUp(movement.StepUpDirection);

                return;
            }

            if (entity.hasSteppingUp)
                entity.RemoveSteppingUp();
        }

        private static MovementStats StatsOf(GameEntity entity)
        {
            return new MovementStats
            {
                MoveSpeed = entity.moveSpeed.Value,
                SwimSpeedShare = entity.swimSpeedShare.Value
            };
        }

        private static void WriteStats(GameEntity entity, MovementStats stats)
        {
            entity.ReplaceMoveSpeed(stats.MoveSpeed);
            entity.ReplaceSwimSpeedShare(stats.SwimSpeedShare);
        }

        private static ClimbState ClimbOf(GameEntity entity)
        {
            return entity.hasClimb ? entity.climb.Value : default(ClimbState);
        }

        private static GlideState GlideOf(GameEntity entity)
        {
            return entity.hasGlide ? entity.glide.Value : default(GlideState);
        }

        private static PlayerCombatState CombatOf(GameEntity entity)
        {
            return new PlayerCombatState
            {
                EquippedWeaponId = entity.equippedWeaponId.Value,
                Action = entity.combatActionState.Value,
                ActionTargetNetworkId = ActionTargetOf(entity),
                BufferedInputUntilTick = entity.combatInputBuffer.ExpiresAtTick,
                BufferedButtons = entity.combatInputBuffer.Buttons,
                BufferedActionYaw = entity.combatInputBuffer.LockedYaw
            };
        }

        private static void WriteCombat(GameEntity entity, PlayerCombatState combat)
        {
            entity.ReplaceEquippedWeaponId(combat.EquippedWeaponId);
            entity.ReplaceCombatActionState(combat.Action);
            entity.ReplaceCombatActionTarget(combat.ActionTargetNetworkId);
            entity.ReplaceCombatInputBuffer(
                combat.BufferedInputUntilTick,
                combat.BufferedButtons,
                combat.BufferedActionYaw
            );
        }

        private static uint ActionTargetOf(GameEntity entity)
        {
            return entity.hasCombatActionTarget ? entity.combatActionTarget.Value : NO_TARGET;
        }

        private static StaminaState StaminaOf(GameEntity entity)
        {
            return new StaminaState
            {
                Current = entity.stamina.Value,
                RegenBlockedUntilTick = entity.staminaRegenBlockedUntilTick.Value
            };
        }

        private static void WriteStamina(GameEntity entity, StaminaState stamina)
        {
            entity.ReplaceStamina(stamina.Current);
            entity.ReplaceStaminaRegenBlockedUntilTick(stamina.RegenBlockedUntilTick);
        }

        private static HealthState HealthOf(GameEntity entity)
        {
            return new HealthState
            {
                Current = entity.health.Current,
                Max = entity.health.Max,
                LastDamagedTick = entity.lastDamagedTick.Value,
                DeathTick = entity.deathTick.Value,
                RespawnAtTick = entity.respawnAtTick.Value,
                IsDead = entity.isDead
            };
        }

        private static void WriteHealth(GameEntity entity, HealthState health)
        {
            entity.ReplaceHealth(health.Current, health.Max);
            entity.ReplaceLastDamagedTick(health.LastDamagedTick);
            entity.ReplaceDeathTick(health.DeathTick);
            entity.ReplaceRespawnAtTick(health.RespawnAtTick);
            entity.isDead = health.IsDead;
        }

        private static AbilityCooldownState AbilitiesOf(GameEntity entity)
        {
            return new AbilityCooldownState
            {
                SlotOneCharges = entity.abilityCharges.AbilityOne,
                SlotTwoCharges = entity.abilityCharges.AbilityTwo,
                SlotThreeCharges = entity.abilityCharges.AbilityThree,
                SlotOneReadyAtTick = entity.abilityCooldowns.AbilityOneReadyAtTick,
                SlotTwoReadyAtTick = entity.abilityCooldowns.AbilityTwoReadyAtTick,
                SlotThreeReadyAtTick = entity.abilityCooldowns.AbilityThreeReadyAtTick
            };
        }

        private static void WriteAbilities(GameEntity entity, AbilityCooldownState abilities)
        {
            entity.ReplaceAbilityCharges(abilities.SlotOneCharges, abilities.SlotTwoCharges, abilities.SlotThreeCharges);
            entity.ReplaceAbilityCooldowns(
                abilities.SlotOneReadyAtTick,
                abilities.SlotTwoReadyAtTick,
                abilities.SlotThreeReadyAtTick
            );
        }
    }
}

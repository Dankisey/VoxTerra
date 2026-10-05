using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net
{
    /// <summary>Переносит предсказываемое состояние игрока между компонентами сущности и шагом.</summary>
    /// <remarks>
    /// Состояние собирается заново каждый тик, поэтому поле, которого нет в обоих методах,
    /// читается нулём и мертво — см. <c>.claude/pitfalls/fishnet.md</c>.
    /// </remarks>
    internal static class PlayerEntityStateCopier
    {
        private const uint NO_TARGET = 0u;

        public static PlayerSimulationState Read(GameEntity entity)
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = entity.position.Value,
                    Velocity = entity.velocity.Value,
                    Direction = entity.direction.Value,
                    Rotation = entity.rotation.Value,
                    Yaw = entity.bodyYaw.Value,
                    IsGrounded = entity.isGrounded,
                    IsSwimming = entity.isSwimming,
                    StepUpDirection = StepUpDirectionOf(entity),
                    IsJumpRequested = false
                },
                CombatModeUntilTick = entity.combatModeUntilTick.Value,
                EquippedWeaponId = entity.equippedWeaponId.Value,
                Action = entity.combatActionState.Value,
                ActionTargetNetworkId = ActionTargetOf(entity),
                BufferedInputUntilTick = entity.combatInputBuffer.ExpiresAtTick,
                BufferedButtons = entity.combatInputBuffer.Buttons,
                BufferedActionYaw = entity.combatInputBuffer.LockedYaw,
                Stamina = entity.stamina.Value,
                StaminaRegenBlockedUntilTick = entity.staminaRegenBlockedUntilTick.Value,
                HealthCurrent = entity.health.Current,
                HealthMax = entity.health.Max,
                LastDamagedTick = entity.lastDamagedTick.Value,
                DeathTick = entity.deathTick.Value,
                RespawnAtTick = entity.respawnAtTick.Value,
                IsDead = entity.isDead,
                AbilityOneCharges = entity.abilityCharges.AbilityOne,
                AbilityTwoCharges = entity.abilityCharges.AbilityTwo,
                AbilityThreeCharges = entity.abilityCharges.AbilityThree,
                AbilityOneReadyAtTick = entity.abilityCooldowns.AbilityOneReadyAtTick,
                AbilityTwoReadyAtTick = entity.abilityCooldowns.AbilityTwoReadyAtTick,
                AbilityThreeReadyAtTick = entity.abilityCooldowns.AbilityThreeReadyAtTick,
                PredictedStatusCount = (byte)entity.combatStatuses.Value.Count,
                MoveSpeed = entity.moveSpeed.Value,
                SwimSpeedShare = entity.swimSpeedShare.Value,
                PendingImpulse = entity.pendingImpulse.Value,
                Climb = ClimbOf(entity),
                Glide = GlideOf(entity)
            };
        }

        public static void Write(GameEntity entity, PlayerSimulationState state)
        {
            MovementState movement = state.Movement;

            entity.ReplacePosition(movement.Position);
            entity.ReplaceVelocity(movement.Velocity);
            entity.ReplaceDirection(movement.Direction);
            entity.ReplaceRotation(movement.Rotation);
            entity.ReplaceBodyYaw(movement.Yaw);
            entity.isGrounded = movement.IsGrounded;
            entity.isSwimming = movement.IsSwimming;
            WriteStepUp(entity, movement);
            entity.ReplaceCombatModeUntilTick(state.CombatModeUntilTick);
            entity.ReplaceEquippedWeaponId(state.EquippedWeaponId);
            entity.ReplaceCombatActionState(state.Action);
            entity.ReplaceCombatActionTarget(state.ActionTargetNetworkId);
            entity.ReplaceCombatInputBuffer(state.BufferedInputUntilTick, state.BufferedButtons, state.BufferedActionYaw);
            entity.ReplaceStamina(state.Stamina);
            entity.ReplaceStaminaRegenBlockedUntilTick(state.StaminaRegenBlockedUntilTick);
            entity.ReplaceHealth(state.HealthCurrent, state.HealthMax);
            entity.ReplaceLastDamagedTick(state.LastDamagedTick);
            entity.ReplaceDeathTick(state.DeathTick);
            entity.ReplaceRespawnAtTick(state.RespawnAtTick);
            entity.isDead = state.IsDead;
            entity.ReplaceAbilityCharges(state.AbilityOneCharges, state.AbilityTwoCharges, state.AbilityThreeCharges);
            entity.ReplaceAbilityCooldowns(
                state.AbilityOneReadyAtTick,
                state.AbilityTwoReadyAtTick,
                state.AbilityThreeReadyAtTick
            );
            entity.ReplaceMoveSpeed(state.MoveSpeed);
            entity.ReplaceSwimSpeedShare(state.SwimSpeedShare);
            entity.ReplacePendingImpulse(state.PendingImpulse);
            entity.ReplaceClimb(state.Climb);
            entity.ReplaceGlide(state.Glide);
        }

        /// <summary>Номера компонентов, которые пишет <see cref="Write"/>: у своего персонажа их ведёт предсказание.</summary>
        /// <remarks>
        /// Выводится прогоном записи на пустой сущности, а не списком рядом: список разошёлся бы
        /// с записью молча. Флаги ставятся «включёнными» — выключенный флаг компонента не заводит.
        /// </remarks>
        public static int[] WrittenComponentIndices()
        {
            GameContext scratch = new GameContext();
            GameEntity entity = scratch.CreateEntity();
            PlayerSimulationState everythingSet = new PlayerSimulationState
            {
                Movement = new MovementState { IsGrounded = true, IsSwimming = true, StepUpDirection = math.forward() },
                IsDead = true
            };

            Write(entity, everythingSet);
            int[] indices = entity.GetComponentIndices();
            entity.Destroy();

            return indices;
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

        /// <remarks>Компонент появляется с первой записью шага: до неё планер сложен.</remarks>
        private static GlideState GlideOf(GameEntity entity)
        {
            return entity.hasGlide ? entity.glide.Value : default(GlideState);
        }

        /// <remarks>Компонент появляется с первой записью шага: до неё игрок ни за что не держался.</remarks>
        private static ClimbState ClimbOf(GameEntity entity)
        {
            return entity.hasClimb ? entity.climb.Value : default(ClimbState);
        }

        /// <remarks>Компонент появляется с первой записью шага: до неё способность ещё никого не выбирала.</remarks>
        private static uint ActionTargetOf(GameEntity entity)
        {
            return entity.hasCombatActionTarget ? entity.combatActionTarget.Value : NO_TARGET;
        }
    }
}

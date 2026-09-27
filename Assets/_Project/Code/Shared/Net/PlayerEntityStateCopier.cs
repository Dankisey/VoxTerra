using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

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
                    IsJumpRequested = false
                },
                CombatModeUntilTick = entity.combatModeUntilTick.Value,
                EquippedWeaponId = entity.equippedWeaponId.Value,
                ActionId = entity.combatActionState.ActionId,
                ActionPhaseIndex = entity.combatActionState.PhaseIndex,
                ActionPhaseStartedAtTick = entity.combatActionState.PhaseStartedAtTick,
                ActionPhaseEndsAtTick = entity.combatActionState.PhaseEndsAtTick,
                ActionStartedAtTick = entity.combatActionState.ActionStartedAtTick,
                ActionInstanceId = entity.combatActionState.ActionInstanceId,
                ComboIndex = entity.combatActionState.ComboIndex,
                LockedYaw = entity.combatActionState.LockedYaw,
                ActionClaimedTick = entity.combatActionState.ClaimedTick,
                ActionRequestId = entity.combatActionState.RequestId,
                ActionTargetNetworkId = ActionTargetOf(entity),
                BufferedInputUntilTick = entity.combatInputBuffer.ExpiresAtTick,
                BufferedButtons = entity.combatInputBuffer.Buttons,
                BufferedActionYaw = entity.combatInputBuffer.LockedYaw,
                Stamina = entity.stamina.Value,
                StaminaRegenBlockedUntilTick = entity.staminaRegenBlockedUntilTick.Value,
                DodgeIFramesUntilTick = entity.dodgeIFramesUntilTick.Value,
                HealthCurrent = entity.health.Current,
                HealthMax = entity.health.Max,
                LastDamagedTick = entity.lastDamagedTick.Value,
                DeathTick = entity.deathTick.Value,
                RespawnAtTick = entity.respawnAtTick.Value,
                SpawnProtectionUntilTick = entity.spawnProtectionUntilTick.Value,
                IsDead = entity.isDead,
                AbilityOneCharges = entity.abilityCharges.AbilityOne,
                AbilityTwoCharges = entity.abilityCharges.AbilityTwo,
                AbilityThreeCharges = entity.abilityCharges.AbilityThree,
                AbilityOneReadyAtTick = entity.abilityCooldowns.AbilityOneReadyAtTick,
                AbilityTwoReadyAtTick = entity.abilityCooldowns.AbilityTwoReadyAtTick,
                AbilityThreeReadyAtTick = entity.abilityCooldowns.AbilityThreeReadyAtTick,
                PredictedStatusCount = (byte)entity.combatStatuses.Value.Count,
                MoveSpeed = entity.moveSpeed.Value,
                PendingImpulse = entity.pendingImpulse.Value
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
            entity.ReplaceCombatModeUntilTick(state.CombatModeUntilTick);
            entity.ReplaceEquippedWeaponId(state.EquippedWeaponId);
            entity.ReplaceCombatActionState(
                state.ActionId,
                state.ActionPhaseIndex,
                state.ActionPhaseStartedAtTick,
                state.ActionPhaseEndsAtTick,
                state.ActionStartedAtTick,
                state.ActionInstanceId,
                state.ComboIndex,
                state.LockedYaw,
                state.ActionClaimedTick,
                state.ActionRequestId
            );
            entity.ReplaceCombatActionTarget(state.ActionTargetNetworkId);
            entity.ReplaceCombatInputBuffer(state.BufferedInputUntilTick, state.BufferedButtons, state.BufferedActionYaw);
            entity.ReplaceStamina(state.Stamina);
            entity.ReplaceStaminaRegenBlockedUntilTick(state.StaminaRegenBlockedUntilTick);
            entity.ReplaceDodgeIFramesUntilTick(state.DodgeIFramesUntilTick);
            entity.ReplaceHealth(state.HealthCurrent, state.HealthMax);
            entity.ReplaceLastDamagedTick(state.LastDamagedTick);
            entity.ReplaceDeathTick(state.DeathTick);
            entity.ReplaceRespawnAtTick(state.RespawnAtTick);
            entity.ReplaceSpawnProtectionUntilTick(state.SpawnProtectionUntilTick);
            entity.isDead = state.IsDead;
            entity.ReplaceAbilityCharges(state.AbilityOneCharges, state.AbilityTwoCharges, state.AbilityThreeCharges);
            entity.ReplaceAbilityCooldowns(
                state.AbilityOneReadyAtTick,
                state.AbilityTwoReadyAtTick,
                state.AbilityThreeReadyAtTick
            );
            entity.ReplaceMoveSpeed(state.MoveSpeed);
            entity.ReplacePendingImpulse(state.PendingImpulse);
        }

        /// <remarks>Компонент появляется с первой записью шага: до неё способность ещё никого не выбирала.</remarks>
        private static uint ActionTargetOf(GameEntity entity)
        {
            return entity.hasCombatActionTarget ? entity.combatActionTarget.Value : NO_TARGET;
        }
    }
}

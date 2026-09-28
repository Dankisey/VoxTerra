using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Net
{
    /// <summary>Достраивает заготовку зеркала своего персонажа до сущности, которую двигает предсказание.</summary>
    /// <remarks>
    /// Добавляет только недостающие компоненты, поэтому повторный вызов безобиден.
    /// Порядок добавления сохраняй: набор способностей ложится до зарядов, потому что
    /// потолок зарядов читается из набора, а без него слоты пусты и зарядов ноль.
    /// </remarks>
    internal static class PredictedEntityCompleter
    {
        public static void Complete(
            GameEntity entity,
            Transform transform,
            BridgeCombatContent content,
            MovementBody body,
            AbilityLoadout loadout
        )
        {
            WriteStartingMovement(entity, transform);
            AddMissingCombatState(entity);
            AddMissingVitals(entity, transform, content);
            AddMissingAbilities(entity, content, loadout);
            AddMissingEffects(entity, body);

            SyncedFieldWriter.WriteBody(entity, body);
        }

        private static void WriteStartingMovement(GameEntity entity, Transform transform)
        {
            entity.ReplacePosition(transform.position);
            entity.ReplaceRotation(transform.rotation);
            entity.ReplaceVelocity(float3.zero);
            entity.ReplaceDirection(float3.zero);
            entity.ReplaceInput(default(InputCommand));
            entity.ReplaceBodyYaw(MovementStep.YawOf(transform.rotation));
            entity.isGrounded = false;
            entity.isLocalPlayer = true;
            entity.isPredictedMovement = true;
        }

        private static void AddMissingCombatState(GameEntity entity)
        {
            if (entity.hasCombatModeUntilTick == false)
                entity.AddCombatModeUntilTick(0u);

            if (entity.hasEquippedWeaponId == false)
                entity.AddEquippedWeaponId((ushort)CombatActionId.Katana);

            if (entity.hasCombatActionState == false)
            {
                entity.AddCombatActionState(
                    (ushort)CombatActionId.None,
                    (byte)CombatActionPhase.Neutral,
                    0u,
                    0u,
                    0u,
                    0u,
                    0,
                    0f,
                    0u,
                    0
                );
            }

            if (entity.hasCombatInputBuffer == false)
                entity.AddCombatInputBuffer(0u, PlayerInputButtons.None, 0f);
        }

        /// <remarks>
        /// Команды и флага PvP зеркало не заводит: сторону решает сервер, и зрителям она едет полями
        /// моста (<c>TryGetTeam</c>). Заглушка «команда 0» у своего зеркала была бы неправдой — у всех
        /// игроков команды разные, а чужие зеркала команды не несут вовсе. На хосте здесь серверная
        /// сущность, и настоящую команду ей уже выдала фабрика.
        /// </remarks>
        private static void AddMissingVitals(GameEntity entity, Transform transform, BridgeCombatContent content)
        {
            if (entity.hasStamina == false)
                entity.AddStamina(content.Dodge.StaminaMax);

            if (entity.hasStaminaRegenBlockedUntilTick == false)
                entity.AddStaminaRegenBlockedUntilTick(0u);

            if (entity.hasDodgeIFramesUntilTick == false)
                entity.AddDodgeIFramesUntilTick(0u);

            if (entity.hasHealth == false)
                entity.AddHealth(content.Health.MaxHealth, content.Health.MaxHealth);

            if (entity.hasLastDamagedTick == false)
                entity.AddLastDamagedTick(0u);

            if (entity.hasDeathTick == false)
                entity.AddDeathTick(0u);

            if (entity.hasRespawnAtTick == false)
                entity.AddRespawnAtTick(0u);

            if (entity.hasSpawnProtectionUntilTick == false)
                entity.AddSpawnProtectionUntilTick(0u);

            if (entity.hasSpawnPosition == false)
                entity.AddSpawnPosition(transform.position);
        }

        private static void AddMissingAbilities(GameEntity entity, BridgeCombatContent content, AbilityLoadout loadout)
        {
            if (entity.hasAbilityLoadout == false)
                SyncedFieldWriter.WriteAbilityLoadout(entity, loadout);

            if (entity.hasAbilityCharges == false)
                AddFullCharges(entity, content);

            if (entity.hasAbilityCooldowns == false)
                entity.AddAbilityCooldowns(0u, 0u, 0u);
        }

        private static void AddMissingEffects(GameEntity entity, MovementBody body)
        {
            if (entity.hasCombatStatuses == false)
                entity.AddCombatStatuses(default(CombatStatusBuffer));

            if (entity.hasPendingImpulse == false)
                entity.AddPendingImpulse(float3.zero);

            if (entity.hasMoveSpeed == false)
                entity.AddMoveSpeed(body.Speed);
        }

        /// <remarks>У каждого слота потолок зарядов свой.</remarks>
        private static void AddFullCharges(GameEntity entity, BridgeCombatContent content)
        {
            AbilitySlots slots = content.AbilitiesOf(entity);

            entity.AddAbilityCharges(
                AbilityRules.FullChargesOf(slots, 0),
                AbilityRules.FullChargesOf(slots, 1),
                AbilityRules.FullChargesOf(slots, 2)
            );
        }
    }
}

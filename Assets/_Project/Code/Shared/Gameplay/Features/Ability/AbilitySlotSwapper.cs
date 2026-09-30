using _Project.Code.Shared.Combat;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Кладёт в слот игрока другую способность вместе с её зарядами и откатом.</summary>
    /// <remarks>
    /// Заряды и срок лежат по слоту, а не по способности, поэтому одна смена номера оставляла
    /// новой способности чужой запас. Новая приходит пустой, а идущий откат прежней не сбрасывается:
    /// иначе перестановка слотов стала бы способом обнулить откат.
    /// </remarks>
    public static class AbilitySlotSwapper
    {
        private const byte NO_CHARGES = 0;

        /// <remarks>В бою набор не меняется: иначе три слота посреди схватки превращаются в весь каталог.</remarks>
        public static bool CanSwap(GameEntity entity, uint tick)
        {
            bool isInCombat = entity.hasCombatModeUntilTick
                && CombatModeRules.IsActive(entity.combatModeUntilTick.Value, tick);

            return isInCombat == false;
        }

        /// <summary>Пустая ссылка делает слот пустым: без зарядов и с нетронутым сроком.</summary>
        public static void PutInSlot(GameEntity entity, int slot, AbilityDefinition ability, uint tick)
        {
            ushort abilityId = CombatDefinition.IdOf(ability);

            PutIdInSlot(entity, slot, abilityId);
            EmptyChargesOf(entity, slot);

            if (ability != null)
                StartRechargeOf(entity, slot, ability, tick);
        }

        private static void PutIdInSlot(GameEntity entity, int slot, ushort abilityId)
        {
            AbilityLoadoutComponent loadout = entity.abilityLoadout;
            ushort first = slot == AbilityRules.FIRST_SLOT ? abilityId : loadout.AbilityOneId;
            ushort second = slot == AbilityRules.SECOND_SLOT ? abilityId : loadout.AbilityTwoId;
            ushort third = slot == AbilityRules.THIRD_SLOT ? abilityId : loadout.AbilityThreeId;

            entity.ReplaceAbilityLoadout(first, second, third);
        }

        private static void EmptyChargesOf(GameEntity entity, int slot)
        {
            AbilityChargesComponent charges = entity.abilityCharges;
            byte first = slot == AbilityRules.FIRST_SLOT ? NO_CHARGES : charges.AbilityOne;
            byte second = slot == AbilityRules.SECOND_SLOT ? NO_CHARGES : charges.AbilityTwo;
            byte third = slot == AbilityRules.THIRD_SLOT ? NO_CHARGES : charges.AbilityThree;

            entity.ReplaceAbilityCharges(first, second, third);
        }

        /// <remarks>
        /// Нулевой откат даёт срок «уже наступил», и восстановление следующего тика заполнит
        /// слот целиком — та же «всегда готова», что у траты.
        /// </remarks>
        private static void StartRechargeOf(GameEntity entity, int slot, AbilityDefinition ability, uint tick)
        {
            AbilityCooldownsComponent cooldowns = entity.abilityCooldowns;
            uint currentReadyAtTick = ReadyAtTickOf(cooldowns, slot);
            uint readyAtTick = AbilityRules.ReadyAtTickWhenRecharging(currentReadyAtTick, ability, tick);
            uint first = slot == AbilityRules.FIRST_SLOT ? readyAtTick : cooldowns.AbilityOneReadyAtTick;
            uint second = slot == AbilityRules.SECOND_SLOT ? readyAtTick : cooldowns.AbilityTwoReadyAtTick;
            uint third = slot == AbilityRules.THIRD_SLOT ? readyAtTick : cooldowns.AbilityThreeReadyAtTick;

            entity.ReplaceAbilityCooldowns(first, second, third);
        }

        private static uint ReadyAtTickOf(AbilityCooldownsComponent cooldowns, int slot)
        {
            return slot switch
            {
                AbilityRules.FIRST_SLOT => cooldowns.AbilityOneReadyAtTick,

                AbilityRules.SECOND_SLOT => cooldowns.AbilityTwoReadyAtTick,

                _ => cooldowns.AbilityThreeReadyAtTick
            };
        }
    }
}

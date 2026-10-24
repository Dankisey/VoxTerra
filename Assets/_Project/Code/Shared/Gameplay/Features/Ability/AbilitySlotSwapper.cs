using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    public static class AbilitySlotSwapper
    {
        private const byte NO_CHARGES = 0;

        public static bool CanSwap(GameEntity entity, uint tick)
        {
            bool isInCombat = entity.hasCombatModeUntilTick
                && CombatModeRules.IsActive(entity.combatModeUntilTick.Value, tick);

            return isInCombat == false;
        }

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

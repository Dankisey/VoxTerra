using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
    /// <summary>Definition трёх способностей в порядке кнопок; пустой слот — null.</summary>
    public readonly struct AbilitySlots
    {
        public const int CAPACITY = 3;

        public readonly AbilityDefinition First;
        public readonly AbilityDefinition Second;
        public readonly AbilityDefinition Third;

        public AbilitySlots(AbilityDefinition first, AbilityDefinition second, AbilityDefinition third)
        {
            First = first;
            Second = second;
            Third = third;
        }

        public AbilityDefinition At(int slot)
        {
            return slot switch
            {
                AbilityRules.FIRST_SLOT => First,

                AbilityRules.SECOND_SLOT => Second,

                AbilityRules.THIRD_SLOT => Third,

                _ => null
            };
        }

        public static AbilitySlots FromCatalog(CombatCatalogData definitions, ushort firstId, ushort secondId, ushort thirdId)
        {
            if (definitions == null)
                return default(AbilitySlots);

            AbilityDefinition first = definitions.AbilityById(firstId);
            AbilityDefinition second = definitions.AbilityById(secondId);
            AbilityDefinition third = definitions.AbilityById(thirdId);

            return new AbilitySlots(first, second, third);
        }
    }
}

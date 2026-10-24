using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Shared.Gameplay.Features.Ability
{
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

        public AbilitySlots(CombatCatalogData definitions, ushort firstId, ushort secondId, ushort thirdId)
        {
            First = definitions == null ? null : definitions.AbilityById(firstId);
            Second = definitions == null ? null : definitions.AbilityById(secondId);
            Third = definitions == null ? null : definitions.AbilityById(thirdId);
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
    }
    }

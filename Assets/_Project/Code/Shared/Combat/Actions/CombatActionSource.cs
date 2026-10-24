using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Combat.Actions
{
    public static class CombatActionSource
    {
        public static CombatSourceKind KindOf(CombatActionDefinition definition)
        {
            return definition is AbilityDefinition ? CombatSourceKind.Ability : CombatSourceKind.Action;
        }

        public static ushort IdOf(CombatActionState action, CombatActionDefinition definition)
        {
            return definition is AbilityDefinition ? definition.Id : action.ActionId;
        }
    }
}

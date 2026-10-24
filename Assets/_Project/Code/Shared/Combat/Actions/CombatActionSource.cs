using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Combat.Actions
{
    public sealed class CombatActionSource
    {
        public CombatSourceKind KindOf(CombatActionDefinition definition)
        {
            return definition is AbilityDefinition ? CombatSourceKind.Ability : CombatSourceKind.Action;
        }

        public ushort IdOf(CombatActionState action, CombatActionDefinition definition)
        {
            return definition is AbilityDefinition ? definition.Id : action.ActionId;
        }
    }
}

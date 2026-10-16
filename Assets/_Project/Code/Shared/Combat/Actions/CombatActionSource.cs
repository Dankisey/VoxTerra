using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;

namespace _Project.Code.Shared.Combat.Actions
{
    /// <summary>Как называется источник эффектов боевого действия в запросах и сообщениях о попадании.</summary>
    /// <remarks>
    /// Способность называет себя своим номером, удар оружия — видом действия (катана): на этой паре стоят
    /// подавление уже показанной косметики владельца и тик, по которому окно парирования судит удар.
    /// </remarks>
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

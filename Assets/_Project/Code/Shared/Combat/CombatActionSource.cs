namespace _Project.Code.Shared.Combat
{
    /// <summary>Как называется источник эффектов боевого действия в запросах и сообщениях о попадании.</summary>
    /// <remarks>
    /// Способность называет себя своим номером, удар оружия — видом действия (катана), как было
    /// всегда: на этой паре стоят подавление уже показанной косметики владельца и то, по какому тику
    /// окно парирования судит удар. Сменить имя удара значит поменять их все разом.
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

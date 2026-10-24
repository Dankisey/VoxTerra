namespace _Project.Code.Shared.Combat.Definitions
{
    public readonly struct CombatDefinitionIdReader
    {
        private const ushort NO_ID = 0;
        public ushort IdOf(CombatDefinition definition)
        {
            return definition == null ? NO_ID : definition.Id;
        }
    }
}

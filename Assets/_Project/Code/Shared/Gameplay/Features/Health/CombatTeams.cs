namespace _Project.Code.Shared.Gameplay.Features.Health
{
    /// <summary>Зарезервированные номера команд, отдельно от принадлежности к фракции мобов.</summary>
    /// <remarks>
    /// Номер CREATURES не выдаётся игрокам. Отношения мобов задаёт MobFaction;
    /// <see cref="TeamRelation"/> использует команды только для пары без фракционных данных или двух игроков.
    /// </remarks>
    public static class CombatTeams
    {
        public const byte CREATURES = byte.MaxValue;
    }
}

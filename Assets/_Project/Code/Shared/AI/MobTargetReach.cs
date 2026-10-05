namespace _Project.Code.Shared.AI
{
    /// <summary>Доходит ли путь до врага: по последнему пути, найденному к нему самому.</summary>
    public enum MobTargetReach : byte
    {
        /// <summary>Пути к врагу ещё нет или он искался к другой точке.</summary>
        Unknown = 0,

        Reachable = 1,

        /// <summary>Путь к врагу обрывается: ближе подойти нельзя.</summary>
        Unreachable = 2
    }
}

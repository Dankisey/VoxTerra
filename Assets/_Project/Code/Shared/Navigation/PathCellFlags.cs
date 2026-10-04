namespace _Project.Code.Shared.Navigation
{
    /// <summary>Что кэш проходимости знает о клетке для одного телосложения — флаги в байте.</summary>
    /// <remarks>
    /// Цены вида в кэш не идут: одни флаги годятся видам с разными ценами воды. Меняющиеся каждую
    /// секунду условия — близость врага, временные зоны — накладываются при поиске, а не здесь.
    /// </remarks>
    public static class PathCellFlags
    {
        public const byte ROOM = 1;
        public const byte SUPPORT = 2;
        public const byte IN_WATER = 4;
        public const byte NEAR_WATER = 8;

        /// <summary>Надбавка вида за клетку по её флагам; отрицательная — туда нельзя.</summary>
        public static float EntryCostOf(byte flags, PathAgent agent)
        {
            if ((flags & IN_WATER) != 0)
                return agent.Costs.Water;

            if ((flags & NEAR_WATER) != 0)
                return agent.Costs.WaterEdge;

            return 0f;
        }
    }
}

namespace _Project.Code.Shared.Combat.Hitboxes
{
    /// <summary>Тик проверяемого тела и нынешний серверный тик в одной оси времени.</summary>
    public readonly struct CombatPoseTime
    {
        public readonly ICombatHistory History;
        public readonly uint ServerTick;
        public readonly uint Tick;

        private CombatPoseTime(ICombatHistory history, uint serverTick, uint tick)
        {
            History = history;
            ServerTick = serverTick;
            Tick = tick;
        }

        public bool IsPresent => Tick == ServerTick;

        public static CombatPoseTime AtPresent(uint tick)
        {
            return new CombatPoseTime(null, tick, tick);
        }

        public static CombatPoseTime AtTick(ICombatHistory history, uint serverTick, uint tick)
        {
            return new CombatPoseTime(history, serverTick, tick);
        }
    }
}

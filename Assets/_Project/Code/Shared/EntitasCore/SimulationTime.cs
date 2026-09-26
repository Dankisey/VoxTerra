namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>Единица игрового времени — тик. Единственное место, где тики превращаются в секунды.</summary>
    public static class SimulationTime
    {
        public const int TICK_RATE = 30;
        public const float TICK_DELTA = 1f / TICK_RATE;

        private const float ROUND_TO_NEAREST = 0.5f;

        /// <summary>Для авторинга: дизайнер задаёт секунды, в компонентах и сети живут тики.</summary>
        public static int SecondsToTicks(float seconds)
        {
            return (int)(seconds * TICK_RATE + ROUND_TO_NEAREST);
        }

        /// <summary>Только для отображения; в логике симуляции нельзя.</summary>
        public static float TicksToSeconds(int ticks)
        {
            return ticks * TICK_DELTA;
        }
    }
}

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>
    /// Единица игрового времени в проекте — тик симуляции, а не секунда.
    /// Здесь лежит единственное место, где частота тика превращается в секунды;
    /// системы берут отсюда <see cref="TICK_DELTA"/> и никогда не смотрят на Time.deltaTime.
    /// </summary>
    public static class SimulationTime
    {
        public const int TICK_RATE = 30;
        public const float TICK_DELTA = 1f / TICK_RATE;

        /// <summary>
        /// Перевод секунд в тики для авторинга: длительности задаются дизайнером в секундах,
        /// а в компонентах и в сети живут только целыми тиками.
        /// </summary>
        public static int SecondsToTicks(float seconds)
        {
            return (int)(seconds * TICK_RATE + 0.5f);
        }

        /// <summary>
        /// Обратный перевод — только для отображения (таймеры в UI, логи).
        /// В логике симуляции пользоваться им нельзя.
        /// </summary>
        public static float TicksToSeconds(int ticks)
        {
            return ticks * TICK_DELTA;
        }
    }
}

namespace _Project.Code.Shared.EntitasCore
{
    public static class SimulationTime
    {
        public const int TICK_RATE = 30;
        public const float TICK_DELTA = 1f / TICK_RATE;

        private const float ROUND_TO_NEAREST = 0.5f;

        public static int SecondsToTicks(float seconds)
        {
            return (int)(seconds * TICK_RATE + ROUND_TO_NEAREST);
        }

        public static float TicksToSeconds(int ticks)
        {
            return ticks * TICK_DELTA;
        }
    }
}

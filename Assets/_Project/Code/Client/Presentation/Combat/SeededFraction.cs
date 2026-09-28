namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Число от нуля до единицы из целочисленного хэша: одинаковое на всех машинах.</summary>
    /// <remarks>
    /// Вместо <c>Random</c> там, где одно событие видят несколько зрителей — облако зоны,
    /// вспышка парирования, — и выглядеть оно обязано у всех одинаково.
    /// </remarks>
    public static class SeededFraction
    {
        private const uint SEED_MULTIPLIER = 747796405u;
        private const uint INDEX_MULTIPLIER = 2891336453u;
        private const uint CHANNEL_MULTIPLIER = 668265263u;
        private const uint FIRST_MIX_MULTIPLIER = 2246822519u;
        private const uint SECOND_MIX_MULTIPLIER = 3266489917u;
        private const uint MANTISSA_MASK = 0xFFFFFFu;
        private const float MANTISSA_RANGE = 0x1000000u;

        public static float Of(uint seed, int index, int channel)
        {
            uint hash = seed * SEED_MULTIPLIER + (uint)index * INDEX_MULTIPLIER + (uint)channel * CHANNEL_MULTIPLIER;
            hash ^= hash >> 15;
            hash *= FIRST_MIX_MULTIPLIER;
            hash ^= hash >> 13;
            hash *= SECOND_MIX_MULTIPLIER;
            hash ^= hash >> 16;

            return (hash & MANTISSA_MASK) / MANTISSA_RANGE;
        }
    }
}

namespace _Project.Code.Shared.Randomness
{
    public static class DeterministicRandom
    {
        private const uint BASIS = 0x811C9DC5u;

        private const uint FIELD_OFFSET = 0x9E3779B9u;

        private const int FRACTION_SHIFT = 8;
        private const float FRACTION_SCALE = 1f / 16777216f;
        private const int HIGH_WORD_SHIFT = 32;

        public static uint Bits(RandomKey key)
        {
            uint hash = BASIS;
            hash = Combine(hash, (uint)key.WorldSeed);
            hash = Combine(hash, (uint)key.Stream);
            hash = Combine(hash, key.Subject);
            hash = Combine(hash, key.Tick);
            hash = Combine(hash, (uint)key.Roll);

            return hash;
        }

        public static float Fraction(RandomKey key)
        {
            uint mantissa = Bits(key) >> FRACTION_SHIFT;

            return mantissa * FRACTION_SCALE;
        }

        // Multiply-high avoids modulo's low-value bias.
        public static int Range(RandomKey key, int minInclusive, int maxExclusive)
        {
            bool isEmpty = maxExclusive <= minInclusive;

            if (isEmpty)
                return minInclusive;

            ulong span = (ulong)((long)maxExclusive - minInclusive);
            ulong offset = (Bits(key) * span) >> HIGH_WORD_SHIFT;

            return (int)(minInclusive + (long)offset);
        }

        public static bool Chance(RandomKey key, float probability)
        {
            return Fraction(key) < probability;
        }

        private static uint Combine(uint hash, uint value)
        {
            return IntegerHash.Mix(hash ^ IntegerHash.Mix(value + FIELD_OFFSET));
        }
    }
}

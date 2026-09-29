namespace _Project.Code.Shared.Randomness
{
    /// <summary>Случайность симуляции: чистая функция от ключа броска, без хранимого состояния.</summary>
    /// <remarks>
    /// Ничего не хранит, поэтому снимок бесплатен, а любой бросок воспроизводится по ключу из лога:
    /// «моб застрял вот тут» прогоняется заново по сиду и номеру тика. Глобальный генератор
    /// движка в симуляции запрещён — запрет стережёт <c>SimulationRandomnessBanTests</c>.
    /// </remarks>
    public static class DeterministicRandom
    {
        /// <summary>Начальное значение перемешивания: ненулевое, иначе нулевой ключ давал бы ноль.</summary>
        private const uint BASIS = 0x811C9DC5u;

        /// <summary>Сдвиг каждого поля перед хэшем: без него поле, равное нулю, не меняло бы ничего.</summary>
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

        /// <summary>Число в <c>[0, 1)</c>. Двадцать четыре бита — ровно мантисса float, поэтому без округления.</summary>
        public static float Fraction(RandomKey key)
        {
            uint mantissa = Bits(key) >> FRACTION_SHIFT;

            return mantissa * FRACTION_SCALE;
        }

        /// <summary>Целое в <c>[min, max)</c>; при пустом диапазоне — <paramref name="minInclusive"/>.</summary>
        /// <remarks>Умножение на старшее слово, а не остаток от деления: у остатка малые числа выпадают чаще.</remarks>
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

        /// <remarks>Хэш после каждого поля делает порядок значимым: сид 1 и тик 2 не равны сиду 2 и тику 1.</remarks>
        private static uint Combine(uint hash, uint value)
        {
            return IntegerHash.Mix(hash ^ IntegerHash.Mix(value + FIELD_OFFSET));
        }
    }
}

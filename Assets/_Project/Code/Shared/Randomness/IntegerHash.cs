namespace _Project.Code.Shared.Randomness
{
    /// <summary>Целочисленный хэш: соседние входы дают несвязанные выходы.</summary>
    /// <remarks>
    /// Одна функция на весь проект — ею пользуются и генератор мира, и случайность симуляции.
    /// Только целые сдвиги, умножения и исключающее «или», поэтому результат одинаков
    /// на любой платформе и в Burst. Менять её нельзя: генератор мира держит на ней золотой хэш.
    /// </remarks>
    public static class IntegerHash
    {
        private const uint FIRST_MULTIPLIER = 0x7FEB352Du;
        private const uint SECOND_MULTIPLIER = 0x846CA68Bu;
        private const int FIRST_SHIFT = 16;
        private const int SECOND_SHIFT = 15;
        private const int THIRD_SHIFT = 16;

        public static uint Mix(uint value)
        {
            value ^= value >> FIRST_SHIFT;
            value *= FIRST_MULTIPLIER;
            value ^= value >> SECOND_SHIFT;
            value *= SECOND_MULTIPLIER;
            value ^= value >> THIRD_SHIFT;

            return value;
        }
    }
}

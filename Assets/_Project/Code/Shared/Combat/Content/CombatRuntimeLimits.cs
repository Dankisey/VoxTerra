namespace _Project.Code.Shared.Combat.Content
{
    /// <summary>Жёсткие пределы value-state боя, который копируется в snapshot целиком.</summary>
    public static class CombatRuntimeLimits
    {
        /// <remarks>
        /// Шестнадцать, а не восемь: со статусами неуязвимости, невидимости, окна парирования,
        /// кадров рывка и защиты появления достижимый набор стартового контента — тринадцать.
        /// </remarks>
        public const int STATUS_CAPACITY = 16;
        public const int STAT_CAPACITY = 16;
        public const int STAT_MODIFIER_CAPACITY = 8;
        public const int TARGET_CAPACITY = 16;
    }
}

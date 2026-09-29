namespace _Project.Code.Shared.Combat
{
    /// <summary>Какое действие идёт, в какой оно фазе и когда фаза кончится — у игрока и у моба одинаково.</summary>
    /// <remarks>
    /// Одна структура на всех, а живёт она по-разному: у игрока её держит снимок reconcile,
    /// потому что владелец переигрывает свои тики, у моба — компонент, потому что его считает
    /// только сервер. Значение по умолчанию — покой: ни действия, ни фазы.
    /// </remarks>
    public struct CombatActionState
    {
        public ushort ActionId;

        public byte PhaseIndex;

        public uint PhaseStartedAtTick;

        public uint PhaseEndsAtTick;

        public uint ActionStartedAtTick;

        /// <summary>Номер запуска: растёт с каждым действием и не сбрасывается, чтобы одно действие не ударило дважды.</summary>
        public uint ActionInstanceId;

        /// <summary>Номер удара в связке, а у способности — номер слота.</summary>
        public byte ComboIndex;

        public float LockedYaw;

        public uint ClaimedTick;

        public ushort RequestId;
    }
}

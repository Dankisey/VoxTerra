namespace _Project.Code.Shared.Net
{
    /// <summary>
    /// Начавшееся действие в том виде, в каком его знает отображение: что запустили,
    /// какой это удар в связке и когда он начался.
    /// </summary>
    /// <remarks>
    /// Существует затем, что источников у этих чисел два и они неравноценны. У владельца
    /// всё приходит из предсказанной сущности вместе с номером стартового тика — клип
    /// встаёт ровно на фазы действия. Зрителю сервер присылает только «какое действие
    /// и какое по счёту», а когда именно оно началось в его собственной оси времени,
    /// не знает никто: пакет уже опоздал на половину RTT. Поэтому стартовый тик здесь
    /// необязателен, и признак этого — отдельное поле, а не ноль в номере тика.
    ///
    /// Счётчик запусков нужен ровно для одного: отличить новое действие от продолжения
    /// текущего. Фаза для этого не годится — второй удар связки начинается той же фазой
    /// замаха, что и первый.
    /// </remarks>
    public readonly struct VisibleCombatAction
    {
        public VisibleCombatAction(
            ushort actionId,
            byte comboIndex,
            uint instanceId,
            uint startedAtTick,
            bool hasStartedAtTick,
            byte phaseIndex = 0,
            uint phaseStartedAtTick = 0u,
            uint phaseEndsAtTick = 0u
        )
        {
            ActionId = actionId;
            ComboIndex = comboIndex;
            InstanceId = instanceId;
            StartedAtTick = startedAtTick;
            HasStartedAtTick = hasStartedAtTick;
            PhaseIndex = phaseIndex;
            PhaseStartedAtTick = phaseStartedAtTick;
            PhaseEndsAtTick = phaseEndsAtTick;
        }

        /// <summary>Номер действия из <c>CombatActionId</c>. Ноль означает «действия нет».</summary>
        public ushort ActionId { get; }

        /// <summary>Номер удара в связке. У действий без связки всегда ноль.</summary>
        public byte ComboIndex { get; }

        /// <summary>Сколько действий этот игрок начал за сессию. Меняется на каждом запуске.</summary>
        public uint InstanceId { get; }

        /// <summary>Тик, в котором действие началось. Осмыслен только вместе с флагом ниже.</summary>
        public uint StartedAtTick { get; }

        /// <summary>Известен ли стартовый тик. У зрителя — нет, движение у него стартует «сейчас».</summary>
        public bool HasStartedAtTick { get; }

        /// <summary>Фаза действия из <c>CombatActionPhase</c>.</summary>
        public byte PhaseIndex { get; }

        /// <summary>Границы текущей фазы. Осмыслены только вместе с <see cref="HasStartedAtTick"/>.</summary>
        public uint PhaseStartedAtTick { get; }

        public uint PhaseEndsAtTick { get; }
    }
}

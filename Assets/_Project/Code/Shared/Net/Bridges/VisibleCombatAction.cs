namespace _Project.Code.Shared.Net.Bridges
{
    /// <summary>Начавшееся действие в том виде, в каком его знает отображение.</summary>
    /// <remarks>
    /// Стартовый тик знает только владелец из предсказанной сущности. Зрителю сервер присылает лишь
    /// действие и номер удара: когда оно началось в его оси, не знает никто — пакет опоздал на полпинга.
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

        /// <summary>Номер из <c>CombatActionId</c>; ноль — действия нет.</summary>
        public ushort ActionId { get; }

        public byte ComboIndex { get; }

        /// <summary>Меняется на каждом запуске.</summary>
        /// <remarks>Отличает новое действие от продолжения: второй удар связки начинается той же фазой, что и первый.</remarks>
        public uint InstanceId { get; }

        public uint StartedAtTick { get; }

        public bool HasStartedAtTick { get; }

        /// <summary>Номер из <c>CombatActionPhase</c>.</summary>
        public byte PhaseIndex { get; }

        /// <summary>Границы фазы осмыслены только вместе с <see cref="HasStartedAtTick"/>.</summary>
        public uint PhaseStartedAtTick { get; }

        public uint PhaseEndsAtTick { get; }
    }
}

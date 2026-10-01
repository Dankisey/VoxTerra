namespace _Project.Code.Shared.Combat
{
    /// <summary>Срабатывает ли триггер инструкции в этот тик действия.</summary>
    /// <remarks>
    /// Ответ считается из фаз definition и тика старта действия, а не из текущей фазы: фазы
    /// двигаются в конце шага владельца и начинаются со следующего тика, поэтому однотиковая
    /// фаза сменяется в том же шаге, в котором завелась, и по фазе её не поймать. Этот же ответ
    /// спрашивают сервер, выпуская эффекты, владелец, показывая свои снаряды и попадания,
    /// и визуальная дорожка клиента, показывая визуал действия.
    /// У действия с зарядом фазы идут не от старта, а от отпускания (<see cref="CombatActionTimeline"/>).
    /// Триггер на событие здесь не срабатывает никогда: его момент решает случившееся, а не фазы.
    /// </remarks>
    public static class ActionTriggerClock
    {
        private const uint ACTION_START = 0u;
        private const int NEVER = 0;
        private const int ONCE = 1;

        /// <summary>Срабатывает ли триггер в этот тик действия, фазы которого идут от его старта.</summary>
        /// <remarks>Для действия, которое копит заряд, этого мало: его фазы идут от отпускания — см. перегрузку с состоянием.</remarks>
        public static bool FiresAt(ActionTriggerData trigger, CombatActionDefinition definition, uint actionStartedAtTick, uint tick)
        {
            if (TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            uint phaseStartTick = CombatActionTimeline.PhaseStartTickOf(definition, actionStartedAtTick, phase);

            return FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        /// <summary>Срабатывает ли триггер в этот тик этого запуска действия — с зарядом или без.</summary>
        public static bool FiresAt(ActionTriggerData trigger, CombatActionDefinition definition, CombatActionState action, uint tick)
        {
            if (TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            if (CombatActionTimeline.TryGetPhaseStartTick(definition, action, phase, out uint phaseStartTick) == false)
                return false;

            return FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        /// <summary>Фаза, к которой привязан триггер.</summary>
        public static bool TryGetPhaseOf(ActionTriggerData trigger, out ActionTriggerPhase phase)
        {
            switch (trigger)
            {
                case PhaseDelayActionTriggerData atDelay:
                    phase = atDelay.Phase;
                    return true;

                case WholePhaseActionTriggerData wholePhase:
                    phase = wholePhase.Phase;
                    return true;

                default:
                    phase = ActionTriggerPhase.Active;
                    return false;
            }
        }

        /// <summary>Лежит ли момент срабатывания внутри своей фазы: иначе инструкция не сработает никогда.</summary>
        public static bool IsInsideItsPhase(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            bool hasPhase = CombatActionTimeline.HasPhase(definition, trigger.Phase);
            bool isWithinPhase = trigger.DelayTicks >= 0 && trigger.DelayTicks < CombatActionTimeline.LengthOf(definition, trigger.Phase);

            return hasPhase && isWithinPhase;
        }

        /// <summary>В скольких тиках действия срабатывает триггер.</summary>
        public static int FiringCountOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            switch (trigger)
            {
                case PhaseDelayActionTriggerData atDelay:
                    return IsInsideItsPhase(atDelay, definition) ? ONCE : NEVER;

                case WholePhaseActionTriggerData wholePhase:
                    bool hasPhase = CombatActionTimeline.HasPhase(definition, wholePhase.Phase);

                    return hasPhase ? CombatActionTimeline.LengthOf(definition, wholePhase.Phase) : NEVER;

                default:
                    return NEVER;
            }
        }

        /// <summary>Первый тик срабатывания, отсчитанный от старта действия.</summary>
        /// <remarks>Нужен, чтобы сравнивать моменты разных инструкций одного действия между собой.</remarks>
        public static uint FirstFiringOffsetOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            switch (trigger)
            {
                case PhaseDelayActionTriggerData atDelay:
                    return CombatActionTimeline.PhaseStartTickOf(definition, ACTION_START, atDelay.Phase) + (uint)atDelay.DelayTicks;

                case WholePhaseActionTriggerData wholePhase:
                    return CombatActionTimeline.PhaseStartTickOf(definition, ACTION_START, wholePhase.Phase);

                default:
                    return ACTION_START;
            }
        }

        /// <summary>Срабатывает ли триггер в этот тик, если его фаза началась на <paramref name="phaseStartTick"/>.</summary>
        /// <remarks>
        /// Нужен тому, кто знает начало фазы, но не старт действия: зритель видит смену фазы,
        /// а тик старта чужого действия ему не приходит. Правило то же, что у перегрузок выше.
        /// </remarks>
        public static bool FiresInPhaseStartedAt(ActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            switch (trigger)
            {
                case PhaseDelayActionTriggerData atDelay:
                    bool isInsideItsPhase = IsInsideItsPhase(atDelay, definition);

                    return isInsideItsPhase && phaseStartTick + (uint)atDelay.DelayTicks == tick;

                case WholePhaseActionTriggerData wholePhase:
                    return IsWithinPhase(wholePhase.Phase, definition, phaseStartTick, tick);

                default:
                    return false;
            }
        }

        private static bool IsWithinPhase(ActionTriggerPhase phase, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            if (CombatActionTimeline.HasPhase(definition, phase) == false)
                return false;

            uint phaseEndTick = phaseStartTick + (uint)CombatActionTimeline.LengthOf(definition, phase);

            return tick >= phaseStartTick && tick < phaseEndTick;
        }
    }
}

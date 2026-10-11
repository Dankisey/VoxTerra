namespace _Project.Code.Shared.Combat
{
    /// <summary>Срабатывает ли триггер инструкции в этот тик действия.</summary>
    /// <remarks>
    /// Один ответ для сервера, предсказания владельца и визуальной дорожки клиента. Триггер на событие
    /// здесь не срабатывает никогда: его момент решает случившееся, а не фазы.
    /// </remarks>
    public static class ActionTriggerClock
    {
        private const uint ACTION_START = 0u;
        private const int NEVER = 0;
        private const int ONCE = 1;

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

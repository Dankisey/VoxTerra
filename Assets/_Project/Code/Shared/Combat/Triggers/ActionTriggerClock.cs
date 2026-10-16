using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Triggers;

namespace _Project.Code.Shared.Combat.Triggers
{
    /// <summary>Общие часы инструкций для сервера, предсказания владельца и визуальной дорожки.</summary>
    /// <remarks>Timeline считает начало фазы, модуль триггера — момент внутри неё. Событие исполняется по памяти действия.</remarks>
    public static class ActionTriggerClock
    {
        private const uint ACTION_START = 0u;
        private const int NEVER = 0;

        /// <remarks>Для действия с зарядом фазы идут от отпускания — нужна перегрузка с состоянием.</remarks>
        public static bool FiresAt(ActionTriggerData trigger, CombatActionDefinition definition, uint actionStartedAtTick, uint tick)
        {
            if (TryGetModule(trigger, out ActionTriggerModule module) == false)
                return false;

            if (module.TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            uint phaseStartTick = CombatActionTimeline.PhaseStartTickOf(definition, actionStartedAtTick, phase);

            return module.FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        /// <summary>Срабатывает ли триггер в этот тик этого запуска действия — с зарядом или без.</summary>
        public static bool FiresAt(ActionTriggerData trigger, CombatActionDefinition definition, CombatActionState action, uint tick)
        {
            if (TryGetModule(trigger, out ActionTriggerModule module) == false)
                return false;

            if (module.TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            if (CombatActionTimeline.TryGetPhaseStartTick(definition, action, phase, out uint phaseStartTick) == false)
                return false;

            return module.FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        public static bool IsRepeating(ActionTriggerData trigger)
        {
            return TryGetModule(trigger, out ActionTriggerModule module) && module.IsRepeating;
        }

        public static bool TryGetEventOf(ActionTriggerData trigger, out ActionEvent actionEvent)
        {
            actionEvent = ActionEvent.Landed;

            return TryGetModule(trigger, out ActionTriggerModule module) && module.TryGetEventOf(trigger, out actionEvent);
        }

        public static bool TryGetPhaseOf(ActionTriggerData trigger, out ActionTriggerPhase phase)
        {
            phase = ActionTriggerPhase.Active;

            return TryGetModule(trigger, out ActionTriggerModule module) && module.TryGetPhaseOf(trigger, out phase);
        }

        /// <summary>Лежит ли момент срабатывания внутри своей фазы.</summary>
        public static bool IsInsideItsPhase(PhaseDelayActionTriggerData trigger, CombatActionDefinition definition)
        {
            return PhaseDelayTriggerModule.IsInsideItsPhase(trigger, definition);
        }

        public static int FiringCountOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            return TryGetModule(trigger, out ActionTriggerModule module) ? module.FiringCountOf(trigger, definition) : NEVER;
        }

        /// <summary>Первый тик срабатывания, отсчитанный от старта действия.</summary>
        public static uint FirstFiringOffsetOf(ActionTriggerData trigger, CombatActionDefinition definition)
        {
            return TryGetModule(trigger, out ActionTriggerModule module) ? module.FirstFiringOffsetOf(trigger, definition) : ACTION_START;
        }

        /// <remarks>Зритель знает начало наблюдённой фазы; правило срабатывания общее с сервером и владельцем.</remarks>
        public static bool FiresInPhaseStartedAt(ActionTriggerData trigger, CombatActionDefinition definition, uint phaseStartTick, uint tick)
        {
            return TryGetModule(trigger, out ActionTriggerModule module)
                && module.FiresInPhaseStartedAt(trigger, definition, phaseStartTick, tick);
        }

        private static bool TryGetModule(ActionTriggerData trigger, out ActionTriggerModule module)
        {
            module = null;

            return trigger != null && ActionTriggerModules.Default.TryGet(trigger.GetType(), out module);
        }
    }
}

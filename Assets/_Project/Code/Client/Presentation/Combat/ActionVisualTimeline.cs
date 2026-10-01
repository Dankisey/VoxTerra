using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Когда в видимом запуске действия начиналась каждая его фаза — для визуальной дорожки.</summary>
    /// <remarks>
    /// Владелец знает тик старта своего действия, и момент инструкции считается так же, как на сервере:
    /// из фаз definition (<see cref="ActionTriggerClock"/>). Поэтому визуал и боевой эффект на одном
    /// триггере случаются в одном тике. Зрителю тик старта чужого действия не приходит: начало фазы он
    /// берёт с тика, в котором увидел её смену, — опоздание на пол-RTT, как у позы.
    ///
    /// Действие с зарядом считается от начала фаз, а не от старта, и у владельца тоже: его фазы идут от
    /// отпускания, а тика отпускания видимое действие не несёт. Его заменяет начало фазы из состояния.
    /// </remarks>
    public sealed class ActionVisualTimeline
    {
        private const int PHASE_COUNT = 4;
        private const int WINDUP_INDEX = 0;
        private const int ACTIVE_INDEX = 1;
        private const int RECOVERY_INDEX = 2;
        private const int FINISH_INDEX = 3;

        private static readonly ActionTriggerPhase[] PhasesInOrder =
        {
            ActionTriggerPhase.Windup,
            ActionTriggerPhase.Active,
            ActionTriggerPhase.Recovery,
            ActionTriggerPhase.Finish
        };

        private readonly uint[] _phaseStartTicks = new uint[PHASE_COUNT];
        private readonly bool[] _hasPhaseStart = new bool[PHASE_COUNT];

        private CombatActionDefinition _definition;
        private uint _actionInstanceId;
        private uint _actionStartedAtTick;
        private bool _isCountedFromActionStart;

        /// <summary>Идёт ли сейчас действие, чью дорожку можно спрашивать.</summary>
        public bool HasAction => _definition != null;

        /// <summary>Запоминает, что видно на этом тике: новый запуск сбрасывает всё, новая фаза получает своё начало.</summary>
        public void Observe(CombatActionDefinition definition, in VisibleCombatAction action, uint tick)
        {
            bool isNewRun = _definition != definition || _actionInstanceId != action.InstanceId;

            if (isNewRun)
                Restart(definition, action);

            if (TryGetTriggerPhaseOf((CombatActionPhase)action.PhaseIndex, out ActionTriggerPhase phase) == false)
                return;

            int index = IndexOf(phase);

            if (_hasPhaseStart[index])
                return;

            uint phaseStartTick = action.HasStartedAtTick ? action.PhaseStartedAtTick : tick;

            RememberPhaseStart(index, phaseStartTick);
            BackFillSkippedPhases(index);
        }

        public void Forget()
        {
            _definition = null;
            _actionInstanceId = 0u;
            ClearPhaseStarts();
        }

        /// <summary>Срабатывает ли триггер визуальной инструкции в этот тик видимого запуска.</summary>
        public bool FiresAt(ActionTriggerData trigger, uint tick)
        {
            if (HasAction == false || trigger == null)
                return false;

            if (_isCountedFromActionStart)
                return ActionTriggerClock.FiresAt(trigger, _definition, _actionStartedAtTick, tick);

            if (ActionTriggerClock.TryGetPhaseOf(trigger, out ActionTriggerPhase phase) == false)
                return false;

            int index = IndexOf(phase);

            return _hasPhaseStart[index]
                && ActionTriggerClock.FiresInPhaseStartedAt(trigger, _definition, _phaseStartTicks[index], tick);
        }

        /// <summary>Видимая фаза в фазах боевого действия. Натяжение и удержание — это замах, выпуск — активная фаза.</summary>
        /// <returns><c>false</c> у фаз вне действия: рывка, прерывания, смерти и покоя.</returns>
        public static bool TryGetTriggerPhaseOf(CombatActionPhase visiblePhase, out ActionTriggerPhase phase)
        {
            switch (visiblePhase)
            {
                case CombatActionPhase.Windup:
                case CombatActionPhase.Draw:
                case CombatActionPhase.Hold:
                    phase = ActionTriggerPhase.Windup;
                    return true;

                case CombatActionPhase.Active:
                case CombatActionPhase.Release:
                    phase = ActionTriggerPhase.Active;
                    return true;

                case CombatActionPhase.Recovery:
                    phase = ActionTriggerPhase.Recovery;
                    return true;

                case CombatActionPhase.Finish:
                    phase = ActionTriggerPhase.Finish;
                    return true;

                default:
                    phase = ActionTriggerPhase.Windup;
                    return false;
            }
        }

        private void Restart(CombatActionDefinition definition, in VisibleCombatAction action)
        {
            ClearPhaseStarts();

            _definition = definition;
            _actionInstanceId = action.InstanceId;
            _actionStartedAtTick = action.StartedAtTick;
            _isCountedFromActionStart = action.HasStartedAtTick && ActionInputRules.IsCharged(definition) == false;
        }

        private void ClearPhaseStarts()
        {
            for (int index = 0; index < PHASE_COUNT; index++)
                _hasPhaseStart[index] = false;
        }

        private void RememberPhaseStart(int index, uint tick)
        {
            _phaseStartTicks[index] = tick;
            _hasPhaseStart[index] = true;
        }

        /// <summary>Достраивает начала фаз, которые прошли между двумя взглядами: кадр бывает реже тика.</summary>
        /// <remarks>
        /// Длины берутся из definition тем же <see cref="CombatActionTimeline"/>, что у сервера. У действия
        /// с зарядом замах длится, сколько держали кнопку, и выпуск длиннее своего definition, поэтому его
        /// фазы назад не выводятся.
        /// </remarks>
        private void BackFillSkippedPhases(int observedIndex)
        {
            if (ActionInputRules.IsCharged(_definition))
                return;

            for (int index = observedIndex - 1; index >= 0; index--)
            {
                if (_hasPhaseStart[index])
                    return;

                uint nextPhaseStartTick = _phaseStartTicks[index + 1];
                uint length = (uint)CombatActionTimeline.LengthOf(_definition, PhasesInOrder[index]);
                bool startsBeforeTickZero = length > nextPhaseStartTick;

                if (startsBeforeTickZero)
                    return;

                RememberPhaseStart(index, nextPhaseStartTick - length);
            }
        }

        private static int IndexOf(ActionTriggerPhase phase)
        {
            return phase switch
            {
                ActionTriggerPhase.Windup => WINDUP_INDEX,

                ActionTriggerPhase.Active => ACTIVE_INDEX,

                ActionTriggerPhase.Recovery => RECOVERY_INDEX,

                _ => FINISH_INDEX
            };
        }
    }
}

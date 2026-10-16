using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Когда в видимом запуске действия начиналась каждая его фаза — для визуальной дорожки.</summary>
    /// <remarks>
    /// Действие с зарядом считается от начала фаз и у владельца: его фазы идут от отпускания, а тика
    /// отпускания видимое действие не несёт.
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

        public bool HasAction => _definition != null;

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

        /// <remarks>
        /// Кадр бывает реже тика. У действия с зарядом замах длится, сколько держали кнопку, поэтому его фазы
        /// назад не выводятся.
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

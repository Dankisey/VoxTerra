using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Actions
{
    public sealed class CombatActionTimeline
    {
        private const int SHORTEST_PHASE_TICKS = 1;
        private const int NO_TICKS = 0;

        private const int RELEASED_PHASE_SHORTEST_TICKS = 2;

        private readonly ActionTriggerPhase[] _phasesInOrder =
        {
            ActionTriggerPhase.Windup,
            ActionTriggerPhase.Active,
            ActionTriggerPhase.Recovery,
            ActionTriggerPhase.Finish
        };
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly CombatActionPhaseReader _combatActionPhaseReader;

        public CombatActionTimeline(
            ActionCharge actionChargeDependency,
            ActionInputRules actionInputRulesDependency,
            CombatActionPhaseReader combatActionPhaseReaderDependency
        )
        {
            _actionCharge = actionChargeDependency;
            _actionInputRules = actionInputRulesDependency;
            _combatActionPhaseReader = combatActionPhaseReaderDependency;
        }

        public bool TryGetPhaseStartTick(CombatActionDefinition definition, CombatActionState action, ActionTriggerPhase phase, out uint tick)
        {
            if (_actionInputRules.IsCharged(definition) == false)
            {
                tick = PhaseStartTickOf(definition, action.ActionStartedAtTick, phase);

                return true;
            }

            return TryGetPhaseStartAfterRelease(definition, action, phase, out tick);
        }

        public uint PhaseStartTickOf(CombatActionDefinition definition, uint actionStartedAtTick, ActionTriggerPhase phase)
        {
            uint tick = actionStartedAtTick;

            if (phase == ActionTriggerPhase.Windup)
                return tick;

            tick += (uint)LengthOf(definition, ActionTriggerPhase.Windup);

            if (phase == ActionTriggerPhase.Active)
                return tick;

            tick += (uint)LengthOf(definition, ActionTriggerPhase.Active);

            if (phase == ActionTriggerPhase.Recovery)
                return tick;

            return tick + (uint)LengthOf(definition, ActionTriggerPhase.Recovery);
        }

        public int LengthOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            int authoredTicks = _combatActionPhaseReader.AuthoredTicksOf(definition, phase);

            if (phase == ActionTriggerPhase.Finish)
                return authoredTicks > NO_TICKS ? authoredTicks : NO_TICKS;

            return authoredTicks > SHORTEST_PHASE_TICKS ? authoredTicks : SHORTEST_PHASE_TICKS;
        }

        private bool TryGetPhaseStartAfterRelease(CombatActionDefinition definition, CombatActionState action, ActionTriggerPhase phase, out uint tick)
        {
            tick = action.ReleasedAtTick;

            bool hasReleasePhase = _actionInputRules.TryGetReleasePhase(definition, out ActionTriggerPhase releasePhase);

            if (_actionCharge.IsCharging(action) || hasReleasePhase == false)
                return false;

            foreach (ActionTriggerPhase next in _phasesInOrder)
            {
                bool isBeforeRelease = next < releasePhase;

                if (isBeforeRelease)
                    continue;

                if (next == phase)
                    return true;

                int length = LengthOf(definition, next);
                bool isReleasedPhase = next == releasePhase;

                tick += (uint)(isReleasedPhase ? math.max(length, RELEASED_PHASE_SHORTEST_TICKS) : length);
            }

            return false;
        }
    }
}

using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Actions
{
    public static class CombatActionTimeline
    {
        private const int SHORTEST_PHASE_TICKS = 1;
        private const int NO_TICKS = 0;

        private const int RELEASED_PHASE_SHORTEST_TICKS = 2;

        private static readonly ActionTriggerPhase[] PhasesInOrder =
        {
            ActionTriggerPhase.Windup,
            ActionTriggerPhase.Active,
            ActionTriggerPhase.Recovery,
            ActionTriggerPhase.Finish
        };

        public static bool TryGetPhaseStartTick(CombatActionDefinition definition, CombatActionState action, ActionTriggerPhase phase, out uint tick)
        {
            if (ActionInputRules.IsCharged(definition) == false)
            {
                tick = PhaseStartTickOf(definition, action.ActionStartedAtTick, phase);

                return true;
            }

            return TryGetPhaseStartAfterRelease(definition, action, phase, out tick);
        }

        public static uint PhaseStartTickOf(CombatActionDefinition definition, uint actionStartedAtTick, ActionTriggerPhase phase)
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

        public static int LengthOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            int authoredTicks = AuthoredTicksOf(definition, phase);

            if (phase == ActionTriggerPhase.Finish)
                return authoredTicks > NO_TICKS ? authoredTicks : NO_TICKS;

            return authoredTicks > SHORTEST_PHASE_TICKS ? authoredTicks : SHORTEST_PHASE_TICKS;
        }

        public static bool HasPhase(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return AuthoredTicksOf(definition, phase) > NO_TICKS;
        }

        public static int AuthoredTicksOf(CombatActionDefinition definition, ActionTriggerPhase phase)
        {
            return phase switch
            {
                ActionTriggerPhase.Windup => definition.WindupTicks,

                ActionTriggerPhase.Active => definition.ActiveTicks,

                ActionTriggerPhase.Recovery => definition.RecoveryTicks,

                _ => definition.FinishTicks
            };
        }

        private static bool TryGetPhaseStartAfterRelease(CombatActionDefinition definition, CombatActionState action, ActionTriggerPhase phase, out uint tick)
        {
            tick = action.ReleasedAtTick;

            bool hasReleasePhase = ActionInputRules.TryGetReleasePhase(definition, out ActionTriggerPhase releasePhase);

            if (ActionCharge.IsCharging(action) || hasReleasePhase == false)
                return false;

            foreach (ActionTriggerPhase next in PhasesInOrder)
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

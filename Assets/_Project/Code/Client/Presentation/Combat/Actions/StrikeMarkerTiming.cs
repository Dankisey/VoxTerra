using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Net.Bridges;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public static class StrikeMarkerTiming
    {
        public static bool TryGetFillShare(in VisibleCombatAction action, uint tick, out float share)
        {
            share = 0f;
            bool isWindup = (CombatActionPhase)action.PhaseIndex == CombatActionPhase.Windup;
            bool isInPhase = tick >= action.PhaseStartedAtTick && tick < action.PhaseEndsAtTick;

            if (isWindup == false || isInPhase == false)
                return false;

            uint windupTicks = action.PhaseEndsAtTick - action.PhaseStartedAtTick;
            uint passedTicks = tick - action.PhaseStartedAtTick;
            share = (passedTicks + 1u) / (float)windupTicks;

            return true;
        }
    }
}

using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    public sealed class MobBrain
    {
        public const int NOT_STARTED = MobBehaviourDefinition.NO_STATE;

        private const int INITIAL_STATE = 0;

        public MobDecision Decide(MobBehaviourDefinition behaviour, int stateIndex, uint enteredAtTick, in MobSituation situation)
        {
            MobSituation current = situation.InStateSince(enteredAtTick);
            int nextIndex = stateIndex;
            uint nextEnteredAtTick = enteredAtTick;
            bool isStarting = behaviour.HasState(stateIndex) == false;

            if (isStarting)
            {
                nextIndex = INITIAL_STATE;
                nextEnteredAtTick = situation.Tick;
            }
            else if (TryFindTransition(behaviour, behaviour.StateAt(stateIndex), current, out int targetIndex))
            {
                nextIndex = targetIndex;
                nextEnteredAtTick = situation.Tick;
            }

            bool hasEntered = isStarting || nextIndex != stateIndex;
            MobDecision decision = new MobDecision();

            if (hasEntered && isStarting == false)
                behaviour.StateAt(stateIndex).Activity?.Exit(current, ref decision);

            return DecisionIn(behaviour.StateAt(nextIndex), nextIndex, nextEnteredAtTick, hasEntered, situation, decision);
        }

        public bool IgnoresEnemies(MobBehaviourDefinition behaviour, int stateIndex)
        {
            int index = behaviour.HasState(stateIndex) ? stateIndex : INITIAL_STATE;
            MobActivityData activity = behaviour.StateAt(index).Activity;

            return activity != null && activity.IgnoresEnemies;
        }

        public uint NextDecisionTick(uint tick, uint networkId, int periodTicks)
        {
            uint period = (uint)math.max(1, periodTicks);
            uint candidate = tick + 1u;
            uint remainder = (candidate + networkId) % period;
            uint wait = (period - remainder) % period;

            return candidate + wait;
        }

        private MobDecision DecisionIn(
            MobStateData state,
            int stateIndex,
            uint enteredAtTick,
            bool hasEntered,
            in MobSituation situation,
            MobDecision decision
        )
        {
            MobSituation inState = situation.InStateSince(enteredAtTick);
            decision.StateIndex = stateIndex;
            decision.EnteredAtTick = enteredAtTick;
            decision.NextDecisionTick = NextDecisionTick(situation.Tick, situation.NetworkId, state.DecisionPeriodTicks);

            if (state.Activity == null)
                return decision;

            if (hasEntered)
                state.Activity.Enter(inState, ref decision);

            state.Activity.Act(inState, ref decision);

            return decision;
        }

        private static bool TryFindTransition(
            MobBehaviourDefinition behaviour,
            MobStateData state,
            in MobSituation situation,
            out int targetIndex
        )
        {
            IReadOnlyList<MobTransitionData> transitions = state.Transitions;

            foreach (MobTransitionData transition in transitions)
            {
                bool isUsable = transition?.Condition != null;

                if (isUsable == false || transition.Condition.IsMet(situation) == false)
                    continue;

                targetIndex = behaviour.IndexOfKey(transition.TargetStateKey);

                if (behaviour.HasState(targetIndex))
                    return true;
            }

            targetIndex = MobBehaviourDefinition.NO_STATE;

            return false;
        }
    }
}

using System.Collections.Generic;
using _Project.Code.Shared.AI.Activities;

namespace _Project.Code.Shared.AI
{
    public static class MobBehaviourValidator
    {
        public static void Validate(MobBehaviourDefinition behaviour, string owner, List<string> errors)
        {
            if (behaviour == null)
            {
                errors.Add(owner + ": behavior is missing; the creature will stand still");

                return;
            }

            if (behaviour.StateCount == 0)
            {
                errors.Add(owner + ": behavior has no states");

                return;
            }

            bool hasValidChaseDistance = behaviour.ChaseDistance > 0f
                && float.IsNaN(behaviour.ChaseDistance) == false
                && float.IsInfinity(behaviour.ChaseDistance) == false;

            if (hasValidChaseDistance == false)
                errors.Add(owner + ": chase distance must be positive and finite");

            HashSet<string> keys = new HashSet<string>();

            for (int i = 0; i < behaviour.StateCount; i++)
                ValidateState(behaviour, behaviour.StateAt(i), owner + ", state " + i, keys, errors);
        }

        private static void ValidateState(
            MobBehaviourDefinition behaviour,
            MobStateData state,
            string owner,
            HashSet<string> keys,
            List<string> errors
        )
        {
            if (state == null)
            {
                errors.Add(owner + ": null entry");

                return;
            }

            string named = owner + " «" + state.Name + "»";

            if (string.IsNullOrEmpty(state.Key))
                errors.Add(named + ": missing key; transitions cannot reference this state");
            else if (keys.Add(state.Key) == false)
                errors.Add(named + ": duplicate key");

            if (state.Activity == null)
                errors.Add(named + ": state activity is missing");

            if (state.Activity is RangedAttackActivityData ranged)
                ValidateRanged(ranged, named, errors);

            if (state.DecisionPeriodTicks < 1)
                errors.Add(named + ": decision period must be at least one tick");

            for (int i = 0; i < state.Transitions.Count; i++)
                ValidateTransition(behaviour, state.Transitions[i], named + ", transition " + i, errors);
        }

        private static void ValidateTransition(MobBehaviourDefinition behaviour, MobTransitionData transition, string owner, List<string> errors)
        {
            if (transition == null)
            {
                errors.Add(owner + ": null entry");

                return;
            }

            if (transition.Condition == null)
                errors.Add(owner + ": condition is missing");

            int targetIndex = behaviour.IndexOfKey(transition.TargetStateKey);

            if (behaviour.HasState(targetIndex) == false)
                errors.Add(owner + ": references a state missing from this behavior");
        }

        private static void ValidateRanged(RangedAttackActivityData ranged, string owner, List<string> errors)
        {
            bool hasValidBand = ranged.MinimumDistance >= 0f
                && ranged.PreferredDistance > ranged.MinimumDistance
                && ranged.MaximumDistance > ranged.PreferredDistance
                && float.IsInfinity(ranged.MaximumDistance) == false;

            if (hasValidBand == false)
                errors.Add(owner + ": ranged distances must be finite with min < preferred < max");

            bool isCornerInsideMinimum = ranged.CornerDistance >= 0f && ranged.CornerDistance <= ranged.MinimumDistance;

            if (isCornerInsideMinimum == false)
                errors.Add(owner + ": cornered distance must not exceed minimum distance");
        }
    }
}

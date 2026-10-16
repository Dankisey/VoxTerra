using System.Collections.Generic;
using _Project.Code.Shared.AI.Activities;

namespace _Project.Code.Shared.AI
{
    /// <summary>Проверяет, что граф поведения собран: состояния есть, у каждого есть действие, переходы ведут в существующие состояния.</summary>
    /// <remarks>
    /// Переход в неизвестное состояние молча не сработал бы никогда, и существо застряло бы без единой ошибки.
    /// Статический, как <c>MobSettingsValidator</c>, который его зовёт: чистая проверка данных без состояния.
    /// </remarks>
    public static class MobBehaviourValidator
    {
        public static void Validate(MobBehaviourDefinition behaviour, string owner, List<string> errors)
        {
            if (behaviour == null)
            {
                errors.Add(owner + ": поведение не задано — существо будет стоять");

                return;
            }

            if (behaviour.StateCount == 0)
            {
                errors.Add(owner + ": в поведении нет ни одного состояния");

                return;
            }

            bool hasValidChaseDistance = behaviour.ChaseDistance > 0f
                && float.IsNaN(behaviour.ChaseDistance) == false
                && float.IsInfinity(behaviour.ChaseDistance) == false;

            if (hasValidChaseDistance == false)
                errors.Add(owner + ": дальность погони должна быть положительным конечным числом");

            HashSet<string> keys = new HashSet<string>();

            for (int i = 0; i < behaviour.StateCount; i++)
                ValidateState(behaviour, behaviour.StateAt(i), owner + ", состояние " + i, keys, errors);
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
                errors.Add(owner + ": пустая запись");

                return;
            }

            string named = owner + " «" + state.Name + "»";

            if (string.IsNullOrEmpty(state.Key))
                errors.Add(named + ": нет ключа — переходы не смогут на него сослаться");
            else if (keys.Add(state.Key) == false)
                errors.Add(named + ": ключ повторяется");

            if (state.Activity == null)
                errors.Add(named + ": не выбрано, что делать в состоянии");

            if (state.Activity is RangedAttackActivityData ranged)
                ValidateRanged(ranged, named, errors);

            if (state.DecisionPeriodTicks < 1)
                errors.Add(named + ": период решений должен быть не меньше тика");

            for (int i = 0; i < state.Transitions.Count; i++)
                ValidateTransition(behaviour, state.Transitions[i], named + ", переход " + i, errors);
        }

        private static void ValidateTransition(MobBehaviourDefinition behaviour, MobTransitionData transition, string owner, List<string> errors)
        {
            if (transition == null)
            {
                errors.Add(owner + ": пустая запись");

                return;
            }

            if (transition.Condition == null)
                errors.Add(owner + ": не выбрано условие");

            int targetIndex = behaviour.IndexOfKey(transition.TargetStateKey);

            if (behaviour.HasState(targetIndex) == false)
                errors.Add(owner + ": ведёт в состояние, которого нет в этом поведении");
        }

        private static void ValidateRanged(RangedAttackActivityData ranged, string owner, List<string> errors)
        {
            bool hasValidBand = ranged.MinimumDistance >= 0f
                && ranged.PreferredDistance > ranged.MinimumDistance
                && ranged.MaximumDistance > ranged.PreferredDistance
                && float.IsInfinity(ranged.MaximumDistance) == false;

            if (hasValidBand == false)
                errors.Add(owner + ": дистанции стрелка должны задавать конечную полосу min < preferred < max");

            bool isCornerInsideMinimum = ranged.CornerDistance >= 0f && ranged.CornerDistance <= ranged.MinimumDistance;

            if (isCornerInsideMinimum == false)
                errors.Add(owner + ": дистанция, на которой стрелка догнали, не должна превышать минимальную");
        }
    }
}

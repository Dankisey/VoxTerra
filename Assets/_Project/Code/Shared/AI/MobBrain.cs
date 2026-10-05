using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    /// <summary>Исполняет граф поведения: проверяет переходы, входит в новое состояние и спрашивает его, что делать.</summary>
    /// <remarks>
    /// Обычный объект, а не набор систем (решение 2026-10-01): ветвистая логика одного существа читается
    /// в одном месте. Своего состояния у него нет — всё приходит снимком и уходит решением, поэтому
    /// один экземпляр обслуживает всех существ, и решение повторяется по тем же данным.
    /// За одно решение — не больше одного перехода: цепочка переходов в одном тике могла бы зациклиться.
    /// При переходе сначала выход из прежнего состояния, затем вход в новое и его первое действие.
    /// </remarks>
    public sealed class MobBrain
    {
        /// <summary>Состояние ещё не начиналось: существо только что появилось.</summary>
        public const int NOT_STARTED = MobBehaviourDefinition.NO_STATE;

        private const int INITIAL_STATE = 0;

        /// <param name="stateIndex">Нынешнее состояние или <see cref="NOT_STARTED"/>.</param>
        /// <param name="enteredAtTick">Тик входа в нынешнее состояние; он главнее одноимённого поля снимка.</param>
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

        /// <summary>Не замечает ли существо врагов в этом состоянии. Не начавшее — смотрит по начальному.</summary>
        public bool IgnoresEnemies(MobBehaviourDefinition behaviour, int stateIndex)
        {
            int index = behaviour.HasState(stateIndex) ? stateIndex : INITIAL_STATE;
            MobActivityData activity = behaviour.StateAt(index).Activity;

            return activity != null && activity.IgnoresEnemies;
        }

        /// <summary>Ближайший тик после <paramref name="tick"/>, в который решает это существо.</summary>
        /// <remarks>
        /// Решения существа ложатся на тики, где <c>(тик + NetworkId)</c> делится на период: при одном
        /// периоде соседи решают в разные тики, и нагрузка не собирается в один.
        /// </remarks>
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

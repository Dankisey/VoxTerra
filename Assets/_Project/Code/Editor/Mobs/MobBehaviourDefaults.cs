using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.AI.Conditions;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Editor.Mobs
{
    public sealed class MobBehaviourDefaults
    {
        public const string IDLE = "Idle";
        public const string WANDER = "Wander";
        public const string CHASE = "Chase";
        public const string ATTACK = "Attack";
        public const string RETURN_HOME = "Return Home";
        public const string FIND_WAY = "Look For A Way";
        public const string GIVE_UP = "Give Up";
        public const string WAIT_ATTACK = "Wait For Attack";
        public const string CHANGE_PHASE = "Change Combat Phase";

        private const int IDLE_PERIOD_TICKS = 10;
        private const int WANDER_PERIOD_TICKS = 10;
        private const int CHASE_PERIOD_TICKS = 3;
        private const int ATTACK_PERIOD_TICKS = 1;
        private const int RETURN_PERIOD_TICKS = 10;
        private const int FIND_WAY_PERIOD_TICKS = 10;
        private const int GIVE_UP_PERIOD_TICKS = 10;
        private const int WAIT_ATTACK_PERIOD_TICKS = 3;
        private const float ARCHER_MIN_DISTANCE = 6f;
        private const float ARCHER_PREFERRED_DISTANCE = 10f;
        private const float ARCHER_MAX_DISTANCE = 16f;

        private const int FIND_WAY_TICKS = 600;
        private const int FIND_WAY_STEP_TICKS = 75;
        private const float FIND_WAY_RADIUS = 5f;
        private const int IGNORE_AFTER_GIVING_UP_TICKS = 150;
        private const int GIVE_UP_TICKS = 30;

        private const int IDLE_MIN_TICKS = 60;
        private const int IDLE_MAX_TICKS = 150;
        private const int WANDER_GIVE_UP_TICKS = 300;
        private const float WANDER_RADIUS = 8f;
        private const float WANDER_SPEED_SHARE = 0.4f;
        private const float LEASH_DISTANCE = 128f;
        private const float BITE_REACH = 1.8f;
        private const float CLOSE_IN_DISTANCE = 1.2f;

        private const float LEAVE_ATTACK_DISTANCE = 3f;

        private const float BRUTE_REACH = 18f;
        private const float BRUTE_CLOSE_IN_DISTANCE = 3.5f;
        private const float BRUTE_LEAVE_ATTACK_DISTANCE = 21f;
        private const float BRUTE_PHASE_HEALTH_SHARE = 0.5f;
        private const byte BRUTE_LATER_PHASE = 1;

        private const float SPEARMAN_REACH = 8f;
        private const float SPEARMAN_CLOSE_IN_DISTANCE = 1.2f;
        private const float SPEARMAN_LEAVE_ATTACK_DISTANCE = 10f;
        private readonly MobBehaviourDefinition.MobBehaviourDefinitionCreator _mobBehaviourDefinitionCreator = new MobBehaviourDefinition.MobBehaviourDefinitionCreator();
        public StatusDefinition FindReturnHomeShield(CombatCatalogData definitions)
        {
            return definitions.StatusById(CombatContentIds.Statuses.RETURN_HOME_SHIELD);
        }

        public MobBehaviourDefinition CreateWolf(StatusDefinition returnHomeShield)
        {
            return CreateMelee(returnHomeShield, BITE_REACH, CLOSE_IN_DISTANCE, LEAVE_ATTACK_DISTANCE);
        }

        public MobBehaviourDefinition CreateBrute(StatusDefinition returnHomeShield, CombatActionDefinition phaseAction = null)
        {
            MobBehaviourDefinition behaviour = CreateMelee(returnHomeShield, BRUTE_REACH, BRUTE_CLOSE_IN_DISTANCE, BRUTE_LEAVE_ATTACK_DISTANCE);

            if (phaseAction != null)
                AddCombatPhase(behaviour, phaseAction);

            return behaviour;
        }

        private void AddCombatPhase(MobBehaviourDefinition behaviour, CombatActionDefinition action)
        {
            List<MobStateData> states = new List<MobStateData>();

            foreach (MobStateData state in behaviour.States)
            {
                if (state.Key == RETURN_HOME)
                {
                    states.Add(state);

                    continue;
                }

                List<MobTransitionData> transitions = new List<MobTransitionData>();

                foreach (MobTransitionData transition in state.Transitions)
                {
                    if (transition.TargetStateKey == RETURN_HOME)
                        transitions.Add(transition);
                }

                transitions.Add(new MobTransitionData(CHANGE_PHASE, PhaseChangeCondition(action)));

                foreach (MobTransitionData transition in state.Transitions)
                {
                    if (transition.TargetStateKey != RETURN_HOME)
                        transitions.Add(transition);
                }

                states.Add(
                    new MobStateData(state.Name, state.Activity, transitions.ToArray())
                    .WithDecisionPeriodTicks(state.DecisionPeriodTicks));
            }

            states.Add(
                new MobStateData(
                CHANGE_PHASE,
                    new StartCombatPhaseActivityData(action, BRUTE_LATER_PHASE),
                    new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                    new MobTransitionData(IDLE,
                        new AllConditionsData(
                    new HasTargetConditionData().WithInvertedAnswer(),
                    new IsActingConditionData().WithInvertedAnswer()
                )),
                    new MobTransitionData(CHASE,
                        new AllConditionsData(new CombatPhaseConditionData(BRUTE_LATER_PHASE),
                    new IsActingConditionData().WithInvertedAnswer()
                ))
            ).WithDecisionPeriodTicks(ATTACK_PERIOD_TICKS));

            behaviour.ApplyStatesForAuthoring(states);
        }

        public void ApplyPhaseChangeForAuthoring(MobBehaviourDefinition behaviour, CombatActionDefinition action)
        {
            foreach (MobStateData state in behaviour.States)
            {
                if (state.Key == CHANGE_PHASE)
                    continue;

                foreach (MobTransitionData transition in state.Transitions)
                {
                    if (transition.TargetStateKey == CHANGE_PHASE)
                        transition.ApplyConditionForAuthoring(PhaseChangeCondition(action));
                }
            }
        }

        private MobConditionData PhaseChangeCondition(CombatActionDefinition action)
        {
            return new AllConditionsData(
                new HealthBelowConditionData(BRUTE_PHASE_HEALTH_SHARE).WithIncludingEqual(),
                new CombatPhaseConditionData(0),
                new IsActingConditionData().WithInvertedAnswer(),
                new HasTargetConditionData(),
                new HasAttackPermissionConditionData(),
                new CanStartActionConditionData(action)
            );
        }

        public MobBehaviourDefinition CreateSpearman(StatusDefinition returnHomeShield)
        {
            return CreateMelee(returnHomeShield, SPEARMAN_REACH, SPEARMAN_CLOSE_IN_DISTANCE, SPEARMAN_LEAVE_ATTACK_DISTANCE);
        }

        private MobBehaviourDefinition CreateMelee(
            StatusDefinition returnHomeShield,
            float reach,
            float closeInDistance,
            float leaveAttackDistance
        )
        {
            return _mobBehaviourDefinitionCreator.Create(
                new MobStateData(
                    IDLE,
                    new IdleActivityData(),
                    new MobTransitionData(CHASE, new HasTargetConditionData()),
                    new MobTransitionData(WANDER, new TimeInStateConditionData(IDLE_MIN_TICKS, IDLE_MAX_TICKS))
                )
                    .WithDecisionPeriodTicks(IDLE_PERIOD_TICKS),
                new MobStateData(
                    WANDER,
                    new WanderActivityData(WANDER_RADIUS, WANDER_SPEED_SHARE),
                    new MobTransitionData(CHASE, new HasTargetConditionData()),
                    new MobTransitionData(IDLE, new ArrivedConditionData()),
                    new MobTransitionData(IDLE, new TimeInStateConditionData(WANDER_GIVE_UP_TICKS, WANDER_GIVE_UP_TICKS))
                )
                    .WithDecisionPeriodTicks(WANDER_PERIOD_TICKS),
                new MobStateData(
                    CHASE,
                    new ChaseActivityData(closeInDistance),
                    new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                    new MobTransitionData(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    new MobTransitionData(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                    new MobTransitionData(ATTACK, new TargetWithinConditionData(reach)),
                    new MobTransitionData(FIND_WAY, new TargetOutOfReachConditionData())
                )
                    .WithDecisionPeriodTicks(CHASE_PERIOD_TICKS),
                new MobStateData(
                    ATTACK,
                    new AttackActivityData(closeInDistance),
                    new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                    new MobTransitionData(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    new MobTransitionData(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                    new MobTransitionData(CHASE, new TargetWithinConditionData(leaveAttackDistance).WithInvertedAnswer())
                )
                    .WithDecisionPeriodTicks(ATTACK_PERIOD_TICKS),
                new MobStateData(
                    FIND_WAY,
                    new FindWayActivityData(FIND_WAY_STEP_TICKS, FIND_WAY_RADIUS),
                    new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                    new MobTransitionData(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    new MobTransitionData(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                    new MobTransitionData(ATTACK, new TargetWithinConditionData(reach)),
                    new MobTransitionData(CHASE, new TargetInReachConditionData()),
                    new MobTransitionData(GIVE_UP, new TimeInStateConditionData(FIND_WAY_TICKS, FIND_WAY_TICKS))
                )
                    .WithDecisionPeriodTicks(FIND_WAY_PERIOD_TICKS),
                new MobStateData(
                    GIVE_UP,
                    new GiveUpActivityData(IGNORE_AFTER_GIVING_UP_TICKS),
                    new MobTransitionData(IDLE, new TimeInStateConditionData(GIVE_UP_TICKS, GIVE_UP_TICKS))
                )
                    .WithDecisionPeriodTicks(GIVE_UP_PERIOD_TICKS),
                new MobStateData(
                    RETURN_HOME,
                    new ReturnHomeActivityData(returnHomeShield),
                    new MobTransitionData(IDLE, new ArrivedConditionData())
                )
                    .WithDecisionPeriodTicks(RETURN_PERIOD_TICKS),
                new MobStateData(
                    WAIT_ATTACK,
                    new WaitForAttackActivityData(),
                    new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                    new MobTransitionData(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    new MobTransitionData(CHASE, new HasAttackPermissionConditionData())
                )
                    .WithDecisionPeriodTicks(WAIT_ATTACK_PERIOD_TICKS)
            );
        }

        public MobBehaviourDefinition CreateArcher(StatusDefinition returnHomeShield)
        {
            MobBehaviourDefinition behaviour = CreateWolf(returnHomeShield);
            List<MobStateData> states = new List<MobStateData>(behaviour.States);

            states[behaviour.IndexOfKey(CHASE)] = new MobStateData(
                CHASE,
                new RangedAttackActivityData(ARCHER_MIN_DISTANCE, ARCHER_PREFERRED_DISTANCE, ARCHER_MAX_DISTANCE),
                new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                new MobTransitionData(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                new MobTransitionData(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                new MobTransitionData(ATTACK, new SeesTargetConditionData()),
                new MobTransitionData(FIND_WAY, new TargetOutOfReachConditionData().WithOnlyWhenUnseen())
            ).WithDecisionPeriodTicks(CHASE_PERIOD_TICKS);

            states[behaviour.IndexOfKey(ATTACK)] = new MobStateData(
                ATTACK,
                new RangedAttackActivityData(ARCHER_MIN_DISTANCE, ARCHER_PREFERRED_DISTANCE, ARCHER_MAX_DISTANCE),
                new MobTransitionData(RETURN_HOME, new FarFromHomeConditionData(LEASH_DISTANCE)),
                new MobTransitionData(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                new MobTransitionData(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                new MobTransitionData(CHASE, new SeesTargetConditionData().WithInvertedAnswer())
            ).WithDecisionPeriodTicks(CHASE_PERIOD_TICKS);

            behaviour.ApplyStatesForAuthoring(states);

            return behaviour;
        }
    }
}

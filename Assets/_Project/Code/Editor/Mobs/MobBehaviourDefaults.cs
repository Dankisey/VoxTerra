using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.AI.Conditions;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовые графы поведения: из них меню контента создаёт ассет, если его ещё нет.</summary>
    /// <remarks>
    /// Числа — стартовые; подобранные в инспекторе ассета меню не переписывает.
    /// Тесты собирают тот же граф, чтобы проверять то, что пойдёт в игру.
    /// </remarks>
    public static class MobBehaviourDefaults
    {
        public const string IDLE = "Idle";
        public const string WANDER = "Wander";
        public const string CHASE = "Chase";
        public const string ATTACK = "Attack";
        public const string RETURN_HOME = "Return Home";
        public const string FIND_WAY = "Look For A Way";
        public const string GIVE_UP = "Give Up";
        public const string WAIT_ATTACK = "Wait For Attack";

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

        /// <summary>Сколько волк ищет путь к недостижимому врагу, прежде чем сдаться.</summary>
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

        /// <summary>Дальше этого враг уходит из атаки обратно в погоню. Больше досягаемости — иначе существо дёргалось бы на границе.</summary>
        private const float LEAVE_ATTACK_DISTANCE = 3f;

        /// <summary>Удар сверху крупного монстра достаёт перед телом шире блока: досягаемость совпадает со строкой таблицы атак.</summary>
        private const float BRUTE_REACH = 6.75f;
        private const float BRUTE_CLOSE_IN_DISTANCE = 3.5f;
        private const float BRUTE_LEAVE_ATTACK_DISTANCE = 9.75f;

        /// <summary>Копейщик входит в бой с дальнего края рывка: ближе вход — и рывок на подходе не выпадал бы.</summary>
        private const float SPEARMAN_REACH = 8f;
        private const float SPEARMAN_CLOSE_IN_DISTANCE = 1.2f;
        private const float SPEARMAN_LEAVE_ATTACK_DISTANCE = 10f;

        /// <summary>Статус-щит дороги домой из боевого каталога или <c>null</c>, если каталог собран без него.</summary>
        public static StatusDefinition FindReturnHomeShield(CombatCatalogData definitions)
        {
            return definitions.StatusById(CombatContentIds.Statuses.RETURN_HOME_SHIELD);
        }

        /// <summary>
        /// Волколак: стоит и бродит у дома, гонится за замеченным, кусает в упор; к недостижимому ищет путь ограниченное время
        /// и сдаётся; за пределом привязки уходит домой.
        /// </summary>
        public static MobBehaviourDefinition CreateWolf(StatusDefinition returnHomeShield)
        {
            return CreateMelee(returnHomeShield, BITE_REACH, CLOSE_IN_DISTANCE, LEAVE_ATTACK_DISTANCE);
        }

        /// <summary>
        /// Крупный монстр: тот же патруль, погоня, поиск пути и возврат, что у волколака, с дистанциями тяжёлого удара.
        /// </summary>
        public static MobBehaviourDefinition CreateBrute(StatusDefinition returnHomeShield)
        {
            return CreateMelee(returnHomeShield, BRUTE_REACH, BRUTE_CLOSE_IN_DISTANCE, BRUTE_LEAVE_ATTACK_DISTANCE);
        }

        /// <summary>
        /// Гоблин-копейщик: тот же патруль, погоня, поиск пути и возврат, что у волколака; в бой входит издали, откуда
        /// уже достаёт рывком, а вблизи колет тычком.
        /// </summary>
        public static MobBehaviourDefinition CreateSpearman(StatusDefinition returnHomeShield)
        {
            return CreateMelee(returnHomeShield, SPEARMAN_REACH, SPEARMAN_CLOSE_IN_DISTANCE, SPEARMAN_LEAVE_ATTACK_DISTANCE);
        }

        /// <param name="reach">С какой дистанции между ступнями погоня переходит в атаку.</param>
        /// <param name="closeInDistance">До какой дистанции существо подходит к врагу вне досягаемости.</param>
        /// <param name="leaveAttackDistance">Дальше этого атака снова становится погоней; больше досягаемости.</param>
        private static MobBehaviourDefinition CreateMelee(
            StatusDefinition returnHomeShield,
            float reach,
            float closeInDistance,
            float leaveAttackDistance
        )
        {
            return MobBehaviourDefinition.Create(
                MobStateData.Create(
                    IDLE,
                    new IdleActivityData(),
                    MobTransitionData.To(CHASE, new HasTargetConditionData()),
                    MobTransitionData.To(WANDER, TimeInStateConditionData.Create(IDLE_MIN_TICKS, IDLE_MAX_TICKS))
                )
                    .WithDecisionPeriodTicks(IDLE_PERIOD_TICKS),
                MobStateData.Create(
                    WANDER,
                    WanderActivityData.Create(WANDER_RADIUS, WANDER_SPEED_SHARE),
                    MobTransitionData.To(CHASE, new HasTargetConditionData()),
                    MobTransitionData.To(IDLE, new ArrivedConditionData()),
                    MobTransitionData.To(IDLE, TimeInStateConditionData.Create(WANDER_GIVE_UP_TICKS, WANDER_GIVE_UP_TICKS))
                )
                    .WithDecisionPeriodTicks(WANDER_PERIOD_TICKS),
                MobStateData.Create(
                    CHASE,
                    ChaseActivityData.Create(closeInDistance),
                    MobTransitionData.To(RETURN_HOME, FarFromHomeConditionData.Create(LEASH_DISTANCE)),
                    MobTransitionData.To(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(ATTACK, TargetWithinConditionData.Create(reach)),
                    MobTransitionData.To(FIND_WAY, new TargetOutOfReachConditionData())
                )
                    .WithDecisionPeriodTicks(CHASE_PERIOD_TICKS),
                MobStateData.Create(
                    ATTACK,
                    AttackActivityData.Create(closeInDistance),
                    MobTransitionData.To(RETURN_HOME, FarFromHomeConditionData.Create(LEASH_DISTANCE)),
                    MobTransitionData.To(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(CHASE, TargetWithinConditionData.Create(leaveAttackDistance).WithInvertedAnswer())
                )
                    .WithDecisionPeriodTicks(ATTACK_PERIOD_TICKS),
                MobStateData.Create(
                    FIND_WAY,
                    FindWayActivityData.Create(FIND_WAY_STEP_TICKS, FIND_WAY_RADIUS),
                    MobTransitionData.To(RETURN_HOME, FarFromHomeConditionData.Create(LEASH_DISTANCE)),
                    MobTransitionData.To(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(ATTACK, TargetWithinConditionData.Create(reach)),
                    MobTransitionData.To(CHASE, new TargetInReachConditionData()),
                    MobTransitionData.To(GIVE_UP, TimeInStateConditionData.Create(FIND_WAY_TICKS, FIND_WAY_TICKS))
                )
                    .WithDecisionPeriodTicks(FIND_WAY_PERIOD_TICKS),
                MobStateData.Create(
                    GIVE_UP,
                    GiveUpActivityData.Create(IGNORE_AFTER_GIVING_UP_TICKS),
                    MobTransitionData.To(IDLE, TimeInStateConditionData.Create(GIVE_UP_TICKS, GIVE_UP_TICKS))
                )
                    .WithDecisionPeriodTicks(GIVE_UP_PERIOD_TICKS),
                MobStateData.Create(
                    RETURN_HOME,
                    ReturnHomeActivityData.Create(returnHomeShield),
                    MobTransitionData.To(IDLE, new ArrivedConditionData())
                )
                    .WithDecisionPeriodTicks(RETURN_PERIOD_TICKS),
                MobStateData.Create(
                    WAIT_ATTACK,
                    new WaitForAttackActivityData(),
                    MobTransitionData.To(RETURN_HOME, FarFromHomeConditionData.Create(LEASH_DISTANCE)),
                    MobTransitionData.To(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                    MobTransitionData.To(CHASE, new HasAttackPermissionConditionData())
                )
                    .WithDecisionPeriodTicks(WAIT_ATTACK_PERIOD_TICKS)
            );
        }

        /// <summary>Тот же патруль, память, очередь и возврат; боевые состояния держат дистанцию для стрельбы.</summary>
        public static MobBehaviourDefinition CreateArcher(StatusDefinition returnHomeShield)
        {
            MobBehaviourDefinition behaviour = CreateWolf(returnHomeShield);
            List<MobStateData> states = new List<MobStateData>(behaviour.States);

            states[behaviour.IndexOfKey(CHASE)] = MobStateData.Create(
                CHASE,
                RangedAttackActivityData.Create(ARCHER_MIN_DISTANCE, ARCHER_PREFERRED_DISTANCE, ARCHER_MAX_DISTANCE),
                MobTransitionData.To(RETURN_HOME, FarFromHomeConditionData.Create(LEASH_DISTANCE)),
                MobTransitionData.To(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                MobTransitionData.To(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                MobTransitionData.To(ATTACK, new SeesTargetConditionData()),
                MobTransitionData.To(FIND_WAY, new TargetOutOfReachConditionData().WithOnlyWhenUnseen())
            ).WithDecisionPeriodTicks(CHASE_PERIOD_TICKS);

            states[behaviour.IndexOfKey(ATTACK)] = MobStateData.Create(
                ATTACK,
                RangedAttackActivityData.Create(ARCHER_MIN_DISTANCE, ARCHER_PREFERRED_DISTANCE, ARCHER_MAX_DISTANCE),
                MobTransitionData.To(RETURN_HOME, FarFromHomeConditionData.Create(LEASH_DISTANCE)),
                MobTransitionData.To(IDLE, new HasTargetConditionData().WithInvertedAnswer()),
                MobTransitionData.To(WAIT_ATTACK, new HasAttackPermissionConditionData().WithInvertedAnswer()),
                MobTransitionData.To(CHASE, new SeesTargetConditionData().WithInvertedAnswer())
            ).WithDecisionPeriodTicks(CHASE_PERIOD_TICKS);

            behaviour.ApplyStatesForAuthoring(states);

            return behaviour;
        }
    }
}

using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    /// <summary>Что существо решило: в каком оно теперь состоянии, куда идти, бить ли и помнить ли врага.</summary>
    /// <remarks>
    /// Пустое решение движения ничего не меняет — существо продолжает идти туда же, куда шло.
    /// Взгляд задаётся заново при каждом решении.
    /// </remarks>
    public struct MobDecision
    {
        /// <summary>Точка прямого бега — далеко за любым рывком: до неё не добегают, курс от неё не плывёт.</summary>
        private const float STRAIGHT_GOAL_DISTANCE = 100f;

        public int StateIndex;
        public uint EnteredAtTick;
        public uint NextDecisionTick;

        public MobMoveOrder Move;

        /// <summary>Куда идти при <see cref="MobMoveOrder.GoTo"/>.</summary>
        public float3 Goal;

        /// <summary>Доля полной скорости бега, от 0 до 1.</summary>
        public float SpeedShare;

        /// <summary>На каком расстоянии от цели можно остановиться, метры.</summary>
        public float StopDistance;

        public bool HasLookGoal;
        public float3 LookGoal;
        public bool LooksWhileMoving;

        public bool WantsAttack;

        /// <summary>Курс атаки в радианах.</summary>
        public float AttackYaw;

        /// <summary>Строка таблицы атак вида.</summary>
        public int AttackIndex;

        public bool ForgetsTarget;

        /// <summary>Свой статус, который наложить на себя; ноль — никакой.</summary>
        public ushort ApplyStatusId;

        /// <summary>Свой статус, который снять с себя; ноль — никакой.</summary>
        public ushort DispelStatusId;

        public bool HealsFully;

        public bool ChangesCombatPhase;
        public byte CombatPhase;

        /// <summary>Какого врага перестать замечать и на сколько тиков; ноль — никого.</summary>
        public uint IgnoredTargetId;

        public int IgnoreTicks;

        public void GoTo(float3 goal, float speedShare, float stopDistance)
        {
            Move = MobMoveOrder.GoTo;
            Goal = goal;
            SpeedShare = speedShare;
            StopDistance = stopDistance;
        }

        /// <remarks>Курс берётся по горизонтали; точка далеко впереди, чтобы бег не кончался «приходом».</remarks>
        public void RunStraight(float3 position, float3 course, float speedShare)
        {
            Move = MobMoveOrder.RunStraight;
            Goal = position + math.normalizesafe(new float3(course.x, 0f, course.z)) * STRAIGHT_GOAL_DISTANCE;
            SpeedShare = speedShare;
            StopDistance = 0f;
        }

        public void Stop()
        {
            Move = MobMoveOrder.Stop;
        }

        public void LookAt(float3 point)
        {
            HasLookGoal = true;
            LookGoal = point;
            LooksWhileMoving = true;
        }

        public void LookAtWhenStopped(float3 point)
        {
            LookAt(point);
            LooksWhileMoving = false;
        }

        public void Attack(float yaw, int index)
        {
            WantsAttack = true;
            AttackYaw = yaw;
            AttackIndex = index;
        }

        public void ForgetTarget()
        {
            ForgetsTarget = true;
        }

        public void ApplyStatus(ushort statusId)
        {
            ApplyStatusId = statusId;
        }

        public void DispelStatus(ushort statusId)
        {
            DispelStatusId = statusId;
        }

        public void HealFully()
        {
            HealsFully = true;
        }

        public void ChangeCombatPhase(byte phase)
        {
            ChangesCombatPhase = true;
            CombatPhase = phase;
        }

        public void IgnoreTarget(uint networkId, int ticks)
        {
            IgnoredTargetId = networkId;
            IgnoreTicks = ticks;
        }
    }
}

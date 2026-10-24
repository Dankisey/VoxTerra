using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    public struct MobDecision
    {
        private const float STRAIGHT_GOAL_DISTANCE = 100f;

        public int StateIndex;
        public uint EnteredAtTick;
        public uint NextDecisionTick;

        public MobMoveOrder Move;

        public float3 Goal;

        public float SpeedShare;

        public float StopDistance;

        public bool HasLookGoal;
        public float3 LookGoal;
        public bool LooksWhileMoving;

        public bool WantsAttack;

        public float AttackYaw;

        public int AttackIndex;

        public bool ForgetsTarget;

        public ushort ApplyStatusId;

        public ushort DispelStatusId;

        public bool HealsFully;

        public bool ChangesCombatPhase;
        public byte CombatPhase;

        public uint IgnoredTargetId;

        public int IgnoreTicks;

        public void GoTo(float3 goal, float speedShare, float stopDistance)
        {
            Move = MobMoveOrder.GoTo;
            Goal = goal;
            SpeedShare = speedShare;
            StopDistance = stopDistance;
        }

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

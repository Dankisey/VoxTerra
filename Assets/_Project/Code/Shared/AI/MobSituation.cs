using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;

namespace _Project.Code.Shared.AI
{
    public struct MobSituation
    {
        public uint Tick;
        public int WorldSeed;
        public uint NetworkId;

        public float3 Position;

        public float HealthShare;

        public byte CombatPhase;

        public bool HasHome;

        public float3 Home;

        public bool HasTarget;

        public bool SeesTarget;

        public float3 TargetPosition;

        public float3 StrikeLead;

        public bool IsActing;

        public float ChaseSpeedShare;

        public float3 ChaseCourse;

        public uint TargetNetworkId;

        public MobTargetReach TargetReach;

        public uint StateEnteredAtTick;

        public bool CanStartAttack;

        public IReadOnlyList<MobAttackOption> Attacks;

        public uint ReadyAttacks;

        public float AttackReach;

        public bool IsDrawingShot;

        public bool HasAttackPermission;

        public float AttackWaitDistance;

        public bool HasArrived;

        public bool IsMoveBlocked;

        public bool IsFlying;

        public bool IsShotBlockedByNonEnemy;

        public float3 ShotStepAside;

        public uint TicksInState => Tick - StateEnteredAtTick;

        public MobSituation InStateSince(uint enteredAtTick)
        {
            MobSituation copy = this;
            copy.StateEnteredAtTick = enteredAtTick;

            return copy;
        }
    }
}

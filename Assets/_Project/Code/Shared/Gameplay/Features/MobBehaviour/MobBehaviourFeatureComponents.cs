using Entitas;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobBehaviour
{
    [Game]
    public sealed class MobBehaviourStateComponent : IComponent
    {
        public int StateIndex;
        public uint EnteredAtTick;
        public uint NextDecisionTick;
    }

    [Game, Replicated]
    public sealed class MobCombatPhaseComponent : IComponent
    {
        public byte Value;
    }

    [Game]
    public sealed class MobCombatPhaseResetSelfRequestComponent : IComponent
    {
    }

    [Game]
    public sealed class MobAttackCooldownsComponent : IComponent
    {
        public MobAttackCooldownBuffer Value;
    }

    [Game]
    public sealed class MobTargetComponent : IComponent
    {
        public uint NetworkId;
        public float3 LastSeenPosition;
        public uint LastSeenTick;
        public bool IsProvoked;
    }

    [Game]
    public sealed class MobSightComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
    }

    [Game]
    public sealed class MobAttackedByComponent : IComponent
    {
        public uint NetworkId;
        public float3 Position;
        public uint Tick;
        public bool IsProvoked;
    }

    [Game]
    public sealed class MobAttackersComponent : IComponent
    {
        public MobAttackerMemory[] Value;
        public uint ClearedAtTick;
    }

    public struct MobAttackerMemory
    {
        public uint NetworkId;
        public float3 Position;
        public uint LastKnownPositionTick;
        public uint LastHitTick;
        public bool IsProvoked;
    }

    [Game]
    public sealed class MobIgnoredTargetComponent : IComponent
    {
        public uint NetworkId;
        public uint UntilTick;
    }

    [Game]
    public sealed class MobShotBlockedByNonEnemyComponent : IComponent
    {
        public float3 StepAside;
    }

    [Game]
    public sealed class MobMoveGoalComponent : IComponent
    {
        public float3 Point;
        public float SpeedShare;
        public float StopDistance;
        public bool IsStraight;
    }

    [Game]
    public sealed class MobLookGoalComponent : IComponent
    {
        public float3 Point;
        public bool WhileMoving;
    }

    [Game]
    public sealed class MobArrivedComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class MobAlertComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class MobLooksWhileMovingComponent : IComponent
    {
    }

    [Game]
    public sealed class MobStatusSelfRequestComponent : IComponent
    {
        public ushort ApplyStatusId;
        public ushort DispelStatusId;
    }

    [Game]
    public sealed class MobFullHealSelfRequestComponent : IComponent
    {
    }

    [Game]
    public sealed class MobAttackSelfRequestComponent : IComponent
    {
        public float Yaw;
        public byte Index;
    }

    [Game, Replicated]
    public sealed class MobAimPointComponent : IComponent
    {
        public float3 Value;
        public uint TargetNetworkId;
    }
}

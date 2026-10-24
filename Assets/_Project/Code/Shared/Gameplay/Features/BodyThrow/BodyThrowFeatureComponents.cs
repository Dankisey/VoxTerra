using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.BodyThrow
{
    [Game]
    public sealed class HoldingBodyComponent : IComponent
    {
        public uint BodyNetworkId;
        public uint ActionInstanceId;

        public ushort EmptyHandActionId;
    }

    [Game, Replicated]
    public sealed class HeldBodyComponent : IComponent
    {
        public uint HolderNetworkId;

        public float3 GrabbedFrom;

        public float3 HoldPoint;

        public uint GrabbedAtTick;

        public int LiftTicks;
    }

    [Game, Replicated]
    public sealed class ThrownBodyComponent : IComponent
    {
        public uint ThrowerNetworkId;
        public ushort HitEffectSetId;
        public ushort LandingEffectSetId;
        public uint LaunchedAtTick;
        public bool HasHit;
    }

    [Game]
    public sealed class ThrowableComponent : IComponent
    {
    }

    [Game]
    public sealed class GrabBodyRequestComponent : IComponent
    {
        public uint HolderNetworkId;
        public float Reach;

        public float3 HandPoint;

        public float3 HoldPoint;

        public int ReachTicks;

        public int LiftTicks;
        public ushort EmptyHandActionId;
    }

    [Game]
    public sealed class ThrowHeldBodyRequestComponent : IComponent
    {
        public uint HolderNetworkId;
        public float LaunchAngleDegrees;
        public float MaxLaunchSpeed;
        public float LeadShare;
        public int MaxLeadTicks;
        public ushort HitEffectSetId;
        public ushort LandingEffectSetId;
    }
}

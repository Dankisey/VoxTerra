using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    [Game, Unique]
    public sealed class NextEffectBatchIdComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class KnockbackShareComponent : IComponent
    {
        public float Value;
    }

    [Game]
    public sealed class StaggeredOnlyInWindowsComponent : IComponent
    {
        public int StaggerTicks;
    }

    [Game]
    public sealed class KnockbackRequestComponent : IComponent
    {
        public uint TargetNetworkId;

        public uint SourceNetworkId;

        public float3 Direction;
        public float Force;
    }

    [Game]
    public sealed class StaggerRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public int DurationTicks;
    }

    [Game]
    public sealed class PendingImpulseComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class CleanseRequestComponent : IComponent
    {
        public uint TargetNetworkId;
    }

    [Game]
    public sealed class ProjectileSpawnRequestComponent : IComponent
    {
        public ushort DefinitionId;
        public uint SourceNetworkId;
        public float3 Origin;
        public float3 Direction;
        public float DamageMultiplier;
        public uint Tick;
    }
}

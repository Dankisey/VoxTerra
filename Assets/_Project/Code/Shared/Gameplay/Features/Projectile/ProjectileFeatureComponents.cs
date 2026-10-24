using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    [Game]
    public sealed class ProjectileComponent : IComponent
    {
        public ushort DefinitionId;
        public uint SourceNetworkId;
        public uint PredictionKey;
        public uint SpawnTick;
        public uint LifetimeEndsAtTick;
        public float DamageMultiplier;

        public float LaunchSpeed;
    }

    [Game]
    public sealed class ProjectileRestingComponent : IComponent
    {
        public uint UntilTick;
        public uint SurfaceNetworkId;
        public float3 LocalPosition;
        public float3 LocalDirection;
    }

    [Game]
    public sealed class ProjectileImpactComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    [Game]
    public sealed class ProjectileParriedEventComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float3 Position;
        public uint Tick;
    }

    [Game]
    public sealed class ProjectileReflectedComponent : IComponent { }
}

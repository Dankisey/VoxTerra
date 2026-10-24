using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    [Game]
    public sealed class MobSpawnKeyComponent : IComponent
    {
        [PrimaryEntityIndex] public MobSpawnKey Value;
    }

    [Game]
    public sealed class DefeatedMobSpawnKeyComponent : IComponent
    {
        [PrimaryEntityIndex] public MobSpawnKey Value;
    }

    [Game]
    public sealed class MobSpawnGroupKeyComponent : IComponent
    {
        [PrimaryEntityIndex] public MobSpawnKey Value;
    }

    [Game]
    public sealed class MobSpawnBoundsComponent : IComponent
    {
        public MobSpawnBounds Value;
    }

    [Game]
    public sealed class MobRespawnCountdownComponent : IComponent
    {
        public int RemainingTicks;
        public uint UpdatedAtTick;
        public bool IsPaused;
    }

    [Game]
    public sealed class MobSpawnDeathRecordedComponent : IComponent
    {
    }
}

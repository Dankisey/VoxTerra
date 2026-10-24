using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Mob
{
    [Game, Replicated]
    public sealed class MobComponent : IComponent
    {
    }

    [Game, Replicated]
    public sealed class MobSpeciesIdComponent : IComponent
    {
        public ushort Value;
    }

    [Game, Replicated]
    public sealed class MobFactionComponent : IComponent
    {
        public MobFaction Value;
        public ulong FriendlyFactions;
        public ulong HostileFactions;
    }

    [Game]
    public sealed class MobHomeComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class MobPackIdComponent : IComponent
    {
        public uint Value;
    }
}

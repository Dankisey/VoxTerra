using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    [Game]
    public sealed class ZoneComponent : IComponent
    {
        public ushort DefinitionId;
        public uint OwnerNetworkId;
        public uint ExpiresAtTick;
        public uint NextTickAt;
        public ZoneOccupantBuffer Occupants;
    }

    [Game]
    public sealed class ZoneSpawnRequestComponent : IComponent
    {
        public ushort DefinitionId;
        public uint OwnerNetworkId;
        public float3 Position;
        public float Potency;
        public uint Tick;
    }
}

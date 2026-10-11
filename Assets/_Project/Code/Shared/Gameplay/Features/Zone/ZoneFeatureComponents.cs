using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <remarks>
    /// Секунд здесь нет, только целые тики: иначе переигранный тик дал бы другое число срабатываний.
    /// Кто внутри, зона помнит номерами, а не ссылками: иначе её не снять снапшотом.
    /// </remarks>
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

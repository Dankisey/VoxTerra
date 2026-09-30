using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Авторитетная зона, стоящая в мире: встречает входящих и повторяет эффекты пребывания.</summary>
    /// <remarks>
    /// Весь её жизненный цикл — целые тики: срок жизни и тик следующего срабатывания пребывания.
    /// Секунд здесь нет, иначе переигранный тик дал бы другое число срабатываний.
    /// Позиция лежит в обычном <c>Position</c>: зона — такая же сущность, как снаряд.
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

    /// <summary>Запрос поставить зону из каталога в точку мира.</summary>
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

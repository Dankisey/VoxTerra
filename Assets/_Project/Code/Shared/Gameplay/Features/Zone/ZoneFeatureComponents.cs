using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Zone
{
    /// <summary>Авторитетная зона, стоящая в мире и повторяющая свои эффекты.</summary>
    /// <remarks>
    /// Весь её жизненный цикл — целые тики: срок жизни и тик следующего срабатывания.
    /// Секунд здесь нет, иначе переигранный тик дал бы другое число срабатываний.
    /// Позиция лежит в обычном <c>Position</c>: зона — такая же сущность, как снаряд.
    /// </remarks>
    [Game]
    public sealed class ZoneComponent : IComponent
    {
        public ushort DefinitionId;
        public uint OwnerNetworkId;
        public uint ExpiresAtTick;
        public uint NextTickAt;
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

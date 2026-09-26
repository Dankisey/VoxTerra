using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Одна эмиссия — один номер на все её запросы; в состоянии, чтобы совпасть при переигрывании.</summary>
    [Game, Unique]
    public sealed class NextEffectBatchIdComponent : IComponent
    {
        public uint Value;
    }

    [Game]
    public sealed class KnockbackRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public float3 Direction;
        public float Force;
    }

    /// <summary>Сам урон действие не прерывает — только этот запрос.</summary>
    [Game]
    public sealed class StaggerRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
    }

    /// <summary>Внешний импульс, ещё не вошедший в скорость.</summary>
    [Game]
    public sealed class PendingImpulseComponent : IComponent
    {
        public float3 Value;
    }

    [Game]
    public sealed class StaggerUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Снять с цели всё, что навесил не союзник: статусы снимает <c>Status</c>, модификаторы — <c>Stats</c>.</summary>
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

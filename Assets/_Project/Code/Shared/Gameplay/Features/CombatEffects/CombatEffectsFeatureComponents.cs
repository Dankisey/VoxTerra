using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects
{
    /// <summary>Счётчик пачек эффектов: одна эмиссия — один номер на все её запросы.</summary>
    /// <remarks>
    /// Живёт в состоянии, а не в поле сервиса: по номеру пачки вампиризм находит урон
    /// именно своего удара, и при повторной симуляции номера обязаны совпасть.
    /// </remarks>
    [Game, Unique]
    public sealed class NextEffectBatchIdComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Запрос оттолкнуть цель в уже посчитанном мировом направлении.</summary>
    [Game]
    public sealed class KnockbackRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public float3 Direction;
        public float Force;
    }

    /// <summary>Запрос прервать действие цели: сам урон действие не прерывает.</summary>
    [Game]
    public sealed class StaggerRequestComponent : IComponent
    {
        public uint TargetNetworkId;
        public int DurationTicks;
    }

    /// <summary>Накопленный за тик внешний импульс, ещё не вошедший в скорость.</summary>
    [Game]
    public sealed class PendingImpulseComponent : IComponent
    {
        public float3 Value;
    }

    /// <summary>Граница тика, до которой цель остаётся прерванной.</summary>
    [Game]
    public sealed class StaggerUntilTickComponent : IComponent
    {
        public uint Value;
    }

    /// <summary>Запрос снять с цели всё, что навесил не союзник.</summary>
    /// <remarks>
    /// Запрос один, а разбирают его две фичи: статусы снимает <c>Status</c>, модификаторы
    /// статов — <c>Stats</c>. Обе стоят в тике ниже источников эффектов, поэтому запрос,
    /// заведённый способностью, виден им обеим в тот же тик.
    /// </remarks>
    [Game]
    public sealed class CleanseRequestComponent : IComponent
    {
        public uint TargetNetworkId;
    }

    /// <summary>Запрос выпустить снаряд из каталога: сам спавн делает фича снарядов.</summary>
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

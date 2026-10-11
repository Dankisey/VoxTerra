using Entitas;
using Entitas.CodeGeneration.Attributes;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <remarks>PredictionKey связывает серверный снаряд с выстрелом, который владелец уже показал у себя.</remarks>
    [Game]
    public sealed class ProjectileComponent : IComponent
    {
        public ushort DefinitionId;
        public uint SourceNetworkId;
        public uint PredictionKey;
        public uint SpawnTick;
        public uint LifetimeEndsAtTick;
        public float DamageMultiplier;

        /// <summary>Скорость на вылете, м/с: урон попадания меняется со скоростью относительно неё.</summary>
        public float LaunchSpeed;
    }

    /// <summary>Стрела уже нанесла попадание и остаётся в блоке или на теле до срока.</summary>
    /// <remarks>Нулевой SurfaceNetworkId — неподвижный блок. Координаты тела заданы относительно его позиции и поворота.</remarks>
    [Game]
    public sealed class ProjectileRestingComponent : IComponent
    {
        public uint UntilTick;
        public uint SurfaceNetworkId;
        public float3 LocalPosition;
        public float3 LocalDirection;
    }

    /// <summary>Пачка эффектов попадания: фильтр защиты находит ещё живую стрелу по её запросу урона.</summary>
    /// <remarks>Живёт до финализации после здоровья. Нужно для парирования, открытого статусом в этом же тике.</remarks>
    [Game]
    public sealed class ProjectileImpactComponent : IComponent
    {
        [PrimaryEntityIndex] public uint Value;
    }

    /// <summary>Раннее отражение ещё не выпускает урон; отдельный факт нужен для общей вспышки парирования.</summary>
    [Game]
    public sealed class ProjectileParriedEventComponent : IComponent
    {
        public uint TargetNetworkId;
        public uint SourceNetworkId;
        public float3 Position;
        public uint Tick;
    }

    /// <summary>Отражённый снаряд начинает отображение с точки контакта, без схождения из руки.</summary>
    [Game]
    public sealed class ProjectileReflectedComponent : IComponent { }
}

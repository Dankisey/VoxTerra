using Entitas;
using Entitas.CodeGeneration.Attributes;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Авторитетные метаданные летящего снаряда.</summary>
    /// <remarks>
    /// Сущность снаряда не является сетевой сущностью игрока: ключ предсказания связывает
    /// серверный spawn с немедленной косметикой владельца, а NetworkId источника нужен
    /// только для обычного pipeline урона. Весь жизненный цикл измеряется тиками.
    /// </remarks>
    [Game]
    public sealed class ProjectileComponent : IComponent
    {
        public ushort DefinitionId;
        public uint SourceNetworkId;
        public uint PredictionKey;
        public uint SpawnTick;
        public uint LifetimeEndsAtTick;
        public float DamageMultiplier;

        /// <summary>Скорость на вылете, м/с: урон попадания растёт и падает со скоростью относительно неё, как у стрелы Minecraft.</summary>
        public float LaunchSpeed;
    }
}

using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Spawn.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Серверный жизненный цикл населения мира.</summary>
    /// <remarks>
    /// После здоровья и поведения: память смерти → уход трупов и дальних мобов → появление свободных мест.
    /// Удаление трупа до записи смерти потеряло бы срок восстановления; новые мобы действуют со следующего тика.
    /// </remarks>
    public sealed class MobSpawnFeature : Feature
    {
        public MobSpawnFeature(SystemsFactory systems) : base(nameof(MobSpawnFeature))
        {
            Add(systems.Get<UpdateMobSpawnMemorySystem>());
            Add(systems.Get<DespawnMobsSystem>());
            Add(systems.Get<SpawnWorldMobsSystem>());
        }
    }
}

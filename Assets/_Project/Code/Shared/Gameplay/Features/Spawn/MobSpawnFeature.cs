using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Spawn.Systems;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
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

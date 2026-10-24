using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public interface IMobSpawnFactory
    {
        GameEntity Create(MobSpeciesDefinition species, Mob.MobSpawn spawn);
        void Destroy(GameEntity entity);
    }
}

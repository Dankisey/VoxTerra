using _Project.Code.Shared.Gameplay.Features.Mob;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    /// <summary>Инфраструктура появления и удаления моба; сервер присоединяет сетевой объект.</summary>
    public interface IMobSpawnFactory
    {
        GameEntity Create(MobSpeciesDefinition species, Mob.MobSpawn spawn);
        void Destroy(GameEntity entity);
    }
}

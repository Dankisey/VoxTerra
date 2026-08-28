using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Убирает запросы спавна снарядов в конце тика.</summary>
    public sealed class CleanupProjectileSpawnRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _requests;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupProjectileSpawnRequestsSystem(Contexts contexts)
        {
            _requests = contexts.game.GetGroup(GameMatcher.ProjectileSpawnRequest);
        }

        public void Cleanup()
        {
            List<GameEntity> requests = _requests.GetEntities(_buffer);

            for (int index = 0; index < requests.Count; index++)
                requests[index].Destroy();
        }
    }
}

using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
    /// <summary>Убирает запросы постановки зоны после всех фич тика.</summary>
    public sealed class CleanupZoneSpawnRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 8;

        private readonly IGroup<GameEntity> _requests;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupZoneSpawnRequestsSystem(Contexts contexts)
        {
            _requests = contexts.game.GetGroup(GameMatcher.ZoneSpawnRequest);
        }

        public void Cleanup()
        {
            List<GameEntity> requests = _requests.GetEntities(_buffer);

            for (int index = 0; index < requests.Count; index++)
                requests[index].Destroy();
        }
    }
}

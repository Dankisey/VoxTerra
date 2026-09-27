using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Zone.Systems
{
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
            foreach (GameEntity request in _requests.GetEntities(_buffer))
                request.Destroy();
        }
    }
}

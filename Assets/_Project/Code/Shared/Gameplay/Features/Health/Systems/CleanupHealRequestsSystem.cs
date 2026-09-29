using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class CleanupHealRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _healRequests;

        public CleanupHealRequestsSystem(Contexts contexts)
        {
            _healRequests = contexts.game.GetGroup(GameMatcher.HealRequest);
        }

        public void Cleanup()
        {
            foreach (GameEntity request in _healRequests.GetEntities(_buffer))
                request.Destroy();
        }
    }
}

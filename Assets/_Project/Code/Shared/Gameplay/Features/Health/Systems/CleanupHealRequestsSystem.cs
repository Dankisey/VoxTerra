using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class CleanupHealRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _healRequests;
        private readonly IGroup<GameEntity> _lifestealRequests;

        public CleanupHealRequestsSystem(Contexts contexts)
        {
            _healRequests = contexts.game.GetGroup(GameMatcher.HealRequest);
            _lifestealRequests = contexts.game.GetGroup(GameMatcher.LifestealRequest);
        }

        public void Cleanup()
        {
            Destroy(_healRequests);
            Destroy(_lifestealRequests);
        }

        private void Destroy(IGroup<GameEntity> group)
        {
            foreach (GameEntity request in group.GetEntities(_buffer))
                request.Destroy();
        }
    }
}

using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Убирает запросы лечения и вампиризма в конце тика.</summary>
    public sealed class CleanupHealRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _healRequests;
        private readonly IGroup<GameEntity> _lifestealRequests;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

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
            List<GameEntity> entities = group.GetEntities(_buffer);

            for (int index = 0; index < entities.Count; index++)
                entities[index].Destroy();
        }
    }
}

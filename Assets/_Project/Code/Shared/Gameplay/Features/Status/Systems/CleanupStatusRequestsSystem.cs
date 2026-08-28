using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Status.Systems
{
    /// <summary>Убирает запросы применения и снятия статусов в конце тика.</summary>
    public sealed class CleanupStatusRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _applyRequests;
        private readonly IGroup<GameEntity> _dispelRequests;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupStatusRequestsSystem(Contexts contexts)
        {
            _applyRequests = contexts.game.GetGroup(GameMatcher.StatusApplyRequest);
            _dispelRequests = contexts.game.GetGroup(GameMatcher.StatusDispelRequest);
        }

        public void Cleanup()
        {
            Destroy(_applyRequests);
            Destroy(_dispelRequests);
        }

        private void Destroy(IGroup<GameEntity> group)
        {
            List<GameEntity> entities = group.GetEntities(_buffer);

            for (int index = 0; index < entities.Count; index++)
                entities[index].Destroy();
        }
    }
}

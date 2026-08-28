using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Убирает запросы толчка, прерывания и ресурса после всех фич тика.</summary>
    public sealed class CleanupCombatEffectRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _knockbacks;
        private readonly IGroup<GameEntity> _staggers;
        private readonly IGroup<GameEntity> _resourceChanges;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupCombatEffectRequestsSystem(Contexts contexts)
        {
            _knockbacks = contexts.game.GetGroup(GameMatcher.KnockbackRequest);
            _staggers = contexts.game.GetGroup(GameMatcher.StaggerRequest);
            _resourceChanges = contexts.game.GetGroup(GameMatcher.ResourceChangeRequest);
        }

        public void Cleanup()
        {
            Destroy(_knockbacks);
            Destroy(_staggers);
            Destroy(_resourceChanges);
        }

        private void Destroy(IGroup<GameEntity> group)
        {
            List<GameEntity> entities = group.GetEntities(_buffer);

            for (int index = 0; index < entities.Count; index++)
                entities[index].Destroy();
        }
    }
}

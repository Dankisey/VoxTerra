using System.Collections.Generic;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Ability.Systems
{
    public sealed class CleanupAbilityUsageRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _requests;

        public CleanupAbilityUsageRequestsSystem(Contexts contexts)
        {
            _requests = contexts.game.GetGroup(GameMatcher.AbilityUsageRequest);
        }

        public void Cleanup()
        {
            foreach (GameEntity request in _requests.GetEntities(_buffer))
                request.Destroy();
        }
    }
}

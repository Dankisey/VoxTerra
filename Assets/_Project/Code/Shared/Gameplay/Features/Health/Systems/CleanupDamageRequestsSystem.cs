using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class CleanupDamageRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _requests;

        public CleanupDamageRequestsSystem(Contexts contexts)
        {
            _requests = contexts.game.GetGroup(GameMatcher.DamageRequest);
        }

        public void Cleanup()
        {
            foreach (GameEntity request in _requests.GetEntities(_buffer))
                request.Destroy();
        }
    }
}

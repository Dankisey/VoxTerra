using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Убирает request и applied event после того, как их увидели все фичи тика.</summary>
    public sealed class CleanupDamageRequestsSystem : ICleanupSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly IGroup<GameEntity> _requests;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);

        public CleanupDamageRequestsSystem(Contexts contexts)
        {
            _requests = contexts.game.GetGroup(GameMatcher.DamageRequest);
        }

        public void Cleanup()
        {
            List<GameEntity> requests = _requests.GetEntities(_buffer);

            for (int i = 0; i < requests.Count; i++)
                requests[i].Destroy();
        }
    }
}

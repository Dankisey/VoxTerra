using _Project.Code.Shared.EntitasCore;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Проверяет форму запроса и существование его живой цели.</summary>
    public sealed class ValidateDamageRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ValidateDamageRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.DamageRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;

            if (request.Amount <= 0f || float.IsNaN(request.Amount) || float.IsInfinity(request.Amount))
                return;

            if (request.TargetNetworkId == 0u || request.OriginalTick > (uint)_game.simulationTick.Value)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasHealth == false || target.isDead)
                return;

            entity.isDamageValidated = true;
        }
    }
}

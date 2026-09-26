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

            bool isValidAmount = request.Amount > 0f && float.IsNaN(request.Amount) == false && float.IsInfinity(request.Amount) == false;
            bool isFromFuture = request.OriginalTick > (uint)_game.simulationTick.Value;

            if (isValidAmount == false || isFromFuture)
                return;

            GameEntity target = LivingEntityFinder.Find(_game, request.TargetNetworkId);

            if (target != null && target.hasHealth)
                entity.isDamageValidated = true;
        }
    }
}

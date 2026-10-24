using _Project.Code.Shared.EntitasCore;
using UnityEngine;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class ValidateDamageRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly LivingEntityFinder _livingEntityFinder;

        public ValidateDamageRequestsSystem(Contexts contexts, LivingEntityFinder livingEntityFinderDependency)
            : base(contexts.game, GameMatcher.DamageRequest)
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;

            bool isValidAmount = request.Amount > 0f && float.IsNaN(request.Amount) == false && float.IsInfinity(request.Amount) == false;
            bool isFromFuture = request.OriginalTick > (uint)_game.simulationTick.Value;

            if (isValidAmount == false || isFromFuture)
                return;

            GameEntity target = _livingEntityFinder.Find(_game, request.TargetNetworkId);

            if (target != null && target.hasHealth)
                entity.isDamageValidated = true;
        }
    }
}

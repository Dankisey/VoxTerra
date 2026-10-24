using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    public sealed class ApplyKnockbackRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly LivingEntityFinder _livingEntityFinder;

        public ApplyKnockbackRequestsSystem(Contexts contexts, LivingEntityFinder livingEntityFinderDependency)
            : base(contexts.game, GameMatcher.KnockbackRequest)
        {
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            KnockbackRequestComponent request = entity.knockbackRequest;

            if (request.Force <= 0f || request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            bool isAliveTarget = _livingEntityFinder.IsLiving(target);

            if (isAliveTarget == false)
                return;

            bool isOwnPush = request.SourceNetworkId == request.TargetNetworkId;
            float share = target.hasKnockbackShare && isOwnPush == false ? target.knockbackShare.Value : 1f;
            float3 impulse = request.Direction * (request.Force * share);
            float3 pending = target.hasPendingImpulse ? target.pendingImpulse.Value : float3.zero;

            target.ReplacePendingImpulse(pending + impulse);
        }
    }
}

using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    public sealed class ApplyStaggerRequestsSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyStaggerRequestsSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.StaggerRequest)
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            StaggerRequestComponent request = entity.staggerRequest;

            if (request.DurationTicks <= 0 || request.TargetNetworkId == 0u)
                return;

            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            uint tick = (uint)_game.simulationTick.Value;

            StaggerRules.StaggerIfAlive(target, request.DurationTicks, tick);
        }
    }
}

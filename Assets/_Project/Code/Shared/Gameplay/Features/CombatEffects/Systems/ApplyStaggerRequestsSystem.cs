using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.CombatEffects.Systems
{
    /// <summary>Прерывает действие цели: сам урон действие не отменяет, отменяет только этот эффект.</summary>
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

            StaggerRules.Apply(
                _game.GetEntityWithNetworkId(request.TargetNetworkId),
                request.DurationTicks,
                (uint)_game.simulationTick.Value);
        }
    }
}

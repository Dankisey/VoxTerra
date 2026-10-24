using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Health;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    public sealed class FilterDamageByPvPSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly PlayerInteraction _playerInteraction;

        public FilterDamageByPvPSystem(Contexts contexts, PlayerInteraction playerInteractionDependency)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageValidated))
        {
            _playerInteraction = playerInteractionDependency;
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity source = request.SourceNetworkId == 0u ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);

            if (target == null || target.isEnabled == false)
                return;

            if (_playerInteraction.CanDamage(source, target) == false)
                return;

            entity.isDamagePvPAccepted = true;
        }
    }
}

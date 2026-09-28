using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Блокирует урон между игроками без взаимного PvP или внутри одной команды.</summary>
    public sealed class FilterDamageByPvPSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public FilterDamageByPvPSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageValidated))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity source = request.SourceNetworkId == 0u ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);

            if (target == null || target.isEnabled == false)
                return;

            if (PlayerInteraction.CanDamage(source, target) == false)
                return;

            entity.isDamagePvPAccepted = true;
        }
    }
}

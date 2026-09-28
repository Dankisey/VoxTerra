using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Блокирует урон, пока цель неуязвима.</summary>
    /// <remarks>Парированный запрос сюда не заходит: флага «отменён» в конвейере нет, есть только «разрешён».</remarks>
    public sealed class FilterInvulnerableDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly DodgeDefinition _dodge;

        public FilterInvulnerableDamageSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted)
                .NoneOf(GameMatcher.DamageParried)
            )
        {
            _game = contexts.game;
            _dodge = catalog.Definitions.Dodge;
        }

        protected override void Execute(GameEntity entity)
        {
            if (entity.isDamageHistoricalStateValidated)
            {
                entity.isDamageAllowed = true;

                return;
            }

            GameEntity target = _game.GetEntityWithNetworkId(entity.damageRequest.TargetNetworkId);

            if (target == null || target.isEnabled == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            bool isInvulnerable = CombatInvulnerability.IsInvulnerable(target, _dodge, tick);

            if (isInvulnerable == false)
                entity.isDamageAllowed = true;
        }
    }
}

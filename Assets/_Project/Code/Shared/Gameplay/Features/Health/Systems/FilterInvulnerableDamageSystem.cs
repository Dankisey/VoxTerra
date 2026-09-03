using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Блокирует урон в защите после появления и в кадрах неуязвимости рывка.</summary>
    /// <remarks>
    /// Уже погашенный парированием запрос сюда не заходит: разрешать урон, который отменили
    /// выше, нельзя, а флага «отменён навсегда» в конвейере нет — есть только «разрешён».
    /// </remarks>
    public sealed class FilterInvulnerableDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;
        private readonly DodgeDefinition _dodge;

        public FilterInvulnerableDamageSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted)
                .NoneOf(GameMatcher.DamageParried))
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

            if (tick < CombatInvulnerability.UntilTick(target, _dodge, tick))
                return;

            entity.isDamageAllowed = true;
        }
    }
}

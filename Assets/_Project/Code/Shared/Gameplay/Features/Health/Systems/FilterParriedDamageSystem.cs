using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Гасит урон, попавший в окно парирования, и отвечает атакующему прерыванием.</summary>
    /// <remarks>
    /// Единственное место боя, где входящий урон <b>порождает</b> встречный эффект. До сих
    /// пор конвейер шёл только в одну сторону: запрос либо доходил до здоровья, либо
    /// отбрасывался фильтром.
    ///
    /// Прерывание применяется тут же, общим <see cref="StaggerRules"/>, а не выпускается
    /// запросом: процессор запросов живёт в фиче эффектов, а она стоит <b>выше</b> здоровья,
    /// и запрос отсюда он не увидел бы вовсе — его снёс бы cleanup в конце того же кадра.
    /// Механика при этом не раздваивается: правило живёт в одном месте, а вызывающих у него
    /// двое.
    ///
    /// Окно проверяется до неуязвимости: удар, отданный неуязвимости, не вернул бы сдачи.
    /// </remarks>
    public sealed class FilterParriedDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public FilterParriedDamageSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted)
                .NoneOf(GameMatcher.DamageParried))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasParryWindow == false)
                return;

            if ((uint)_game.simulationTick.Value >= target.parryWindow.UntilTick)
                return;

            entity.isDamageParried = true;

            if (request.SourceNetworkId == 0u)
                return;

            StaggerRules.Apply(
                _game.GetEntityWithNetworkId(request.SourceNetworkId),
                target.parryWindow.StaggerTicks,
                (uint)_game.simulationTick.Value);
        }
    }
}

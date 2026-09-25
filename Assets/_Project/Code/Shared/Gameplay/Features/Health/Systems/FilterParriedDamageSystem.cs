using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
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
    ///
    /// <b>Окно ловит один удар и закрывается.</b> Иначе одно нажатие держит защиту весь свой
    /// срок, и парирование превращается в блок. Закрытое окно заодно гасит обводку — игрок
    /// видит, что оно израсходовано, тем же способом, каким видел, что оно открыто.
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

            // Окно закрывается тем же ударом, который в него попал: оно ловит один удар,
            // а не держит защиту до конца срока. Обводка гаснет вместе с ним, и игрок видит,
            // что парирование израсходовано.
            target.ReplaceParryWindow((uint)_game.simulationTick.Value, target.parryWindow.StaggerTicks);
            EndGuard(target);

            if (request.SourceNetworkId == 0u)
                return;

            ApplyStagger(request, target);
        }

        /// <summary>Снимает стойку защиты: окно израсходовано, держать её больше не за чем.</summary>
        /// <remarks>
        /// Действие парирования длится ровно столько, сколько открыто окно, поэтому после
        /// пойманного удара оно обязано кончиться вместе с ним. Иначе персонаж продолжает
        /// стоять с клинком перед собой ещё несколько секунд и показывает защиту, которой
        /// у него уже нет.
        ///
        /// Кончается именно действие, а не фаза: следующая фаза этого же действия снова
        /// была бы стойкой. Прерыванием это делать нельзя — прерывают атакующего, а не того,
        /// кто удачно защитился.
        /// </remarks>
        private void EndGuard(GameEntity target)
        {
            if (target.hasCombatActionState == false)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            CombatActionStateComponent action = target.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Ability)
                return;

            target.ReplaceCombatActionState(
                (ushort)CombatActionId.None,
                (byte)CombatActionPhase.Neutral,
                tick,
                tick,
                action.ActionStartedAtTick,
                action.ActionInstanceId,
                0,
                action.LockedYaw,
                action.ClaimedTick,
                action.RequestId);
        }

        private void ApplyStagger(DamageRequestComponent request, GameEntity target)
        {
            StaggerRules.Apply(
                _game.GetEntityWithNetworkId(request.SourceNetworkId),
                target.parryWindow.StaggerTicks,
                (uint)_game.simulationTick.Value);
        }
    }
}

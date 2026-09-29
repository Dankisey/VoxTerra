using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Гасит урон, попавший в окно парирования, и откладывает ответ атакующему.</summary>
    /// <remarks>
    /// Единственное место, где входящий урон порождает встречный эффект. Сами эффекты ответа отсюда
    /// не выпускаются: процессоры стоят выше по тику и запрос уже не увидят, а очистка его снесёт.
    /// Поэтому остаётся отложенный запрос, и его выпускает <c>EmitParryRepliesSystem</c> следующим тиком.
    /// Стоит до неуязвимости — иначе ответ потерялся бы. Окно ловит один удар и закрывается им.
    /// </remarks>
    public sealed class FilterParriedDamageSystem : IteratingSystem
    {
        private const uint NO_SOURCE = 0u;

        private readonly GameContext _game;

        public FilterParriedDamageSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted).NoneOf(GameMatcher.DamageParried))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity attacker = request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);
            uint tick = (uint)_game.simulationTick.Value;
            uint judgedTick = ParryWindowRules.JudgedTickOf(request, attacker, tick);

            if (IsParryingAt(target, judgedTick) == false)
                return;

            entity.isDamageParried = true;
            SpendParryWindow(target, tick);
            EndGuard(target, tick);

            if (attacker != null)
                DeferReply(target, attacker);
        }

        private void DeferReply(GameEntity parrier, GameEntity attacker)
        {
            ParryWindowComponent window = parrier.parryWindow;

            _game.CreateEntity().AddParryReplyRequest(
                parrier.networkId.Value,
                attacker.networkId.Value,
                window.AbilityId,
                window.EffectIndex
            );
        }

        private static bool IsParryingAt(GameEntity target, uint tick)
        {
            bool hasWindow = target != null && target.isEnabled && target.hasParryWindow;

            return hasWindow && ParryWindowRules.IsOpenAt(target.parryWindow, tick);
        }

        /// <remarks>
        /// Окно ловит один удар и схлопывается в пустое <c>[сейчас, сейчас)</c>: не поймает ни следующий,
        /// ни заявленный раньше. Вместе с ним гаснет обводка — игрок видит, что защита израсходована.
        /// </remarks>
        private static void SpendParryWindow(GameEntity target, uint tick)
        {
            target.ReplaceParryWindow(tick, tick, target.parryWindow.AbilityId, target.parryWindow.EffectIndex);
        }

        /// <remarks>
        /// Стойка защиты кончается вместе с окном, иначе персонаж показывает защиту, которой уже нет.
        /// Кончается само действие, а не фаза, и не прерыванием — прерывают атакующего.
        /// </remarks>
        private static void EndGuard(GameEntity target, uint tick)
        {
            if (target.hasCombatActionState == false)
                return;

            CombatActionState action = target.combatActionState.Value;

            if (action.ActionId != (ushort)CombatActionId.Ability)
                return;

            target.ReplaceCombatActionState(CombatActionStateMachine.EndedEarly(action, tick));
        }
    }
}

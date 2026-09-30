using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Гасит урон, попавший в окно парирования, и откладывает ответ атакующему.</summary>
    /// <remarks>
    /// Единственное место, где входящий урон порождает встречный эффект. Сами эффекты ответа отсюда
    /// не выпускаются: процессоры стоят выше по тику и запрос уже не увидят, а очистка его снесёт.
    /// Поэтому остаётся отложенный запрос, и его выпускает <c>EmitParryRepliesSystem</c> следующим тиком.
    /// Стоит до неуязвимости — иначе ответ потерялся бы. Окно ловит один удар: пойманный удар
    /// снимает статус с окном целиком, а тик удара остаётся на цели — по нему предсказание,
    /// опоздавшее к закрытию окна, узнаёт отбитый удар.
    /// </remarks>
    public sealed class FilterParriedDamageSystem : IteratingSystem
    {
        private const uint NO_SOURCE = 0u;
        private const ushort NO_REPLY = 0;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;

        public FilterParriedDamageSystem(Contexts contexts, CombatCatalog catalog)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted).NoneOf(GameMatcher.DamageParried))
        {
            _game = contexts.game;
            _catalog = catalog;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity attacker = request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);
            uint tick = (uint)_game.simulationTick.Value;
            uint judgedTick = ParryWindowRules.JudgedTickOf(request, attacker, tick);
            int windowIndex = ParryWindowRules.OpenWindowAt(target, _catalog.Definitions, judgedTick);

            if (windowIndex == ParryWindowRules.NO_WINDOW)
                return;

            ushort replyEffectSetId = ReplyOf(target.combatStatuses.Value.EntryAt(windowIndex));

            entity.isDamageParried = true;
            StatusRemover.RemoveAt(target, windowIndex);
            target.ReplaceParryCaughtAtTick(judgedTick);
            EndGuard(target, tick);

            if (attacker != null)
                DeferReply(target, attacker, replyEffectSetId);
        }

        /// <remarks>Ответ берётся из того статуса, чьё окно поймало удар, а не из первого попавшегося.</remarks>
        private ushort ReplyOf(CombatStatusEntry window)
        {
            StatusDefinition definition = _catalog.Definitions.StatusById(window.StatusId);

            if (definition == null || definition.TryGetLastingEffect(out ParryWindowLastingEffectData parry) == false)
                return NO_REPLY;

            return CombatDefinition.IdOf(parry.Reply);
        }

        private void DeferReply(GameEntity parrier, GameEntity attacker, ushort replyEffectSetId)
        {
            _game.CreateEntity().AddParryReplyRequest(
                parrier.networkId.Value,
                attacker.networkId.Value,
                replyEffectSetId
            );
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

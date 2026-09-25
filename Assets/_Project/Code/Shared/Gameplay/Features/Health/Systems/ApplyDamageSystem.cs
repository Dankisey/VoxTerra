using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;
using CombatModeRules = _Project.Code.Shared.Combat.CombatMode;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <summary>Списывает прошедший фильтры урон и оставляет однотиковый applied event.</summary>
    /// <remarks>
    /// Здесь же перемножаются два статовых множителя: <see cref="CombatStatKind.DamageDealt"/>
    /// того, кто бьёт, и <see cref="CombatStatKind.DamageTaken"/> того, кого бьют. Место
    /// выбрано самым последним сознательно — к нему запрос уже прошёл проверку, PvP
    /// и неуязвимость, и число, попавшее в <c>DamageApplied</c>, совпадает со списанным
    /// здоровьем. Умножь раньше — и отменённый фильтром урон всё равно потянул бы за собой
    /// пересчёт, а цифра над головой разошлась бы с потерянным здоровьем.
    /// </remarks>
    public sealed class ApplyDamageSystem : IteratingSystem
    {
        private readonly GameContext _game;

        public ApplyDamageSystem(Contexts contexts)
            : base(contexts.game, GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamageAllowed)
                .NoneOf(GameMatcher.DamageApplied))
        {
            _game = contexts.game;
        }

        protected override void Execute(GameEntity entity)
        {
            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);

            if (target == null || target.isEnabled == false || target.hasHealth == false || target.isDead)
                return;

            float current = math.max(0f, target.health.Current);

            if (current <= 0f)
                return;

            float applied = math.min(current, request.Amount * OutgoingMultiplier(request.SourceNetworkId) * IncomingMultiplier(target));
            target.ReplaceHealth(current - applied, target.health.Max);
            target.ReplaceLastDamagedTick((uint)_game.simulationTick.Value);
            ExtendCombatMode(target, request.SourceNetworkId);
            RevealBothSides(target, request);
            entity.AddDamageApplied(applied);
        }

        /// <summary>Множитель бьющего. Источник мог умереть или уйти — тогда единица.</summary>
        private float OutgoingMultiplier(uint sourceNetworkId)
        {
            GameEntity source = sourceNetworkId == 0u ? null : _game.GetEntityWithNetworkId(sourceNetworkId);

            return source == null || source.hasCombatStats == false
                ? 1f
                : source.combatStats.Value.MultiplierOf(CombatStatKind.DamageDealt);
        }

        /// <summary>Множитель получающего. Им работает метка и любой другой дебафф уязвимости.</summary>
        private static float IncomingMultiplier(GameEntity target)
        {
            return target.hasCombatStats == false
                ? 1f
                : target.combatStats.Value.MultiplierOf(CombatStatKind.DamageTaken);
        }

        /// <summary>
        /// Снимает невидимость и с получившего урон, и с нанёсшего.
        /// </summary>
        /// <remarks>
        /// Правило живёт здесь, а не в фиче невидимости, потому что «урон случился» известно
        /// ровно в этой точке: выше по тику запрос ещё может отвалиться на проверке, PvP,
        /// парировании или неуязвимости, и снимать укрытие за несостоявшийся удар нельзя.
        ///
        /// Обе стороны сразу: спрятавшийся выдаёт себя и когда ударил сам, и когда его задели.
        ///
        /// <b>Непрямой урон не выдаёт никого.</b> Ловушка, в которую наступили, и горение —
        /// это не удар: бьющего в этот момент нет ни с одной стороны, и прятаться от того,
        /// что уже стоит на земле, игрок права не теряет. Флаг приходит из данных эффекта,
        /// а не выводится из вида источника: зона умеет и прямой урон тоже.
        /// </remarks>
        private void RevealBothSides(GameEntity target, DamageRequestComponent request)
        {
            if (request.IsIndirect)
                return;

            CombatInvisibility.Reveal(target);

            if (request.SourceNetworkId == 0u)
                return;

            CombatInvisibility.Reveal(_game.GetEntityWithNetworkId(request.SourceNetworkId));
        }

        private void ExtendCombatMode(GameEntity target, uint sourceNetworkId)
        {
            if (target.hasCombatModeUntilTick == false)
                return;

            bool shouldExtend = true;
            GameEntity source = sourceNetworkId == 0u ? null : _game.GetEntityWithNetworkId(sourceNetworkId);

            if (source != null && source.isEnabled && source.hasPosition && target.hasPosition && target.hasVelocity)
            {
                shouldExtend = CombatModeRules.ShouldExtendFromDamage(
                    target.position.Value,
                    source.position.Value,
                    target.velocity.Value);
            }

            if (shouldExtend)
            {
                target.ReplaceCombatModeUntilTick(CombatModeRules.ExtendedUntil(
                    target.combatModeUntilTick.Value,
                    (uint)_game.simulationTick.Value,
                    CombatModeRules.ACTION_DURATION_TICKS));
            }
        }
    }
}

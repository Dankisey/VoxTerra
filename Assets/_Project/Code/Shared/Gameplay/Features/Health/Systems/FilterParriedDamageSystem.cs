using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
    /// <remarks>
    /// Эффекты ответа отсюда не выпускаются: процессоры стоят выше по тику, а очистка снесла бы запрос.
    /// Ответ выпускает <c>EmitParryRepliesSystem</c> следующим тиком. Стоит до неуязвимости — иначе ответ потерялся бы.
    /// </remarks>
    public sealed class FilterParriedDamageSystem : IExecuteSystem
    {
        private const uint NO_SOURCE = 0u;
        private const ushort NO_REPLY = 0;
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly ParryGuard _guard;
        private readonly ProjectileParry _projectileParry;
        private readonly IGroup<GameEntity> _damage;
        private readonly IGroup<GameEntity> _acceptedDamage;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _batchBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byTargetThenSourceThenBatch = CompareRequests;

        public FilterParriedDamageSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _guard = new ParryGuard(catalog.Definitions);
            _projectileParry = new ProjectileParry(_game, world, catalog);
            _damage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted).NoneOf(GameMatcher.DamageParried));
            _acceptedDamage = _game.GetGroup(GameMatcher.AllOf(GameMatcher.DamageRequest, GameMatcher.DamagePvPAccepted));
        }

        public void Execute()
        {
            List<GameEntity> damage = _damage.GetEntities(_buffer);
            damage.Sort(_byTargetThenSourceThenBatch);

            foreach (GameEntity entity in damage)
                FilterIfOpen(entity);
        }

        private void FilterIfOpen(GameEntity entity)
        {
            if (entity.isDamageParried)
                return;

            DamageRequestComponent request = entity.damageRequest;
            GameEntity target = _game.GetEntityWithNetworkId(request.TargetNetworkId);
            GameEntity attacker = request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);

            if (IsUnparryable(request, attacker))
                return;

            uint tick = (uint)_game.simulationTick.Value;
            uint judgedTick = ParryWindowRules.JudgedTickOf(request, attacker, tick);

            if (_guard.TryCatch(target, judgedTick, tick, out ushort replyEffectSetId) == false)
                return;

            entity.isDamageParried = true;

            if (request.SourceKind == CombatSourceKind.Projectile)
            {
                ParryProjectileBatch(request);
                GameEntity projectile = _game.GetEntityWithProjectileImpact(request.EffectBatchId);

                if (projectile != null)
                    _projectileParry.ReflectCaught(projectile, target);

                return;
            }

            bool isMeleeAttack = request.SourceKind == CombatSourceKind.Action || request.SourceKind == CombatSourceKind.Ability;
            bool hasReply = replyEffectSetId != NO_REPLY;

            if (attacker != null && isMeleeAttack && hasReply)
                DeferReply(target, attacker, replyEffectSetId);
        }

        /// <remarks>
        /// Запрос удара несёт вид действия, а не его определение: определение — у нынешнего действия атакующего,
        /// который бьёт в этот же тик. Окно не тратится: следующий парируемый удар оно ещё поймает.
        /// Брошенное тело не парируется никогда: бросивший к этому тику уже занят другим.
        /// </remarks>
        private bool IsUnparryable(DamageRequestComponent request, GameEntity attacker)
        {
            if (request.SourceKind == CombatSourceKind.ThrownBody)
                return true;

            bool isStrike = request.SourceKind == CombatSourceKind.Action && attacker != null && attacker.hasCombatActionState;
            CombatActionDefinition action = isStrike ? _definitions.ActionById(attacker.combatActionState.Value.DefinitionId) : null;

            return action != null && action.IsUnparryable;
        }

        private void ParryProjectileBatch(DamageRequestComponent caught)
        {
            foreach (GameEntity damage in _acceptedDamage.GetEntities(_batchBuffer))
            {
                DamageRequestComponent request = damage.damageRequest;
                bool isSameContact = request.SourceKind == CombatSourceKind.Projectile
                    && request.EffectBatchId == caught.EffectBatchId
                    && request.TargetNetworkId == caught.TargetNetworkId;

                if (isSameContact)
                    damage.isDamageParried = true;
            }
        }

        private void DeferReply(GameEntity parrier, GameEntity attacker, ushort replyEffectSetId)
        {
            _game.CreateEntity().AddParryReplyRequest(
                parrier.networkId.Value,
                attacker.networkId.Value,
                replyEffectSetId
            );
        }

        private static int CompareRequests(GameEntity left, GameEntity right)
        {
            DamageRequestComponent leftRequest = left.damageRequest;
            DamageRequestComponent rightRequest = right.damageRequest;
            int byTarget = leftRequest.TargetNetworkId.CompareTo(rightRequest.TargetNetworkId);

            if (byTarget != 0)
                return byTarget;

            int bySource = leftRequest.SourceNetworkId.CompareTo(rightRequest.SourceNetworkId);

            return bySource != 0 ? bySource : leftRequest.EffectBatchId.CompareTo(rightRequest.EffectBatchId);
        }
    }
}

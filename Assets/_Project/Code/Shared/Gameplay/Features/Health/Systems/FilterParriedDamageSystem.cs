using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Entitas;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Health.Systems
{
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
        private readonly Comparison<GameEntity> _byTargetThenSourceThenBatch;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MovementStep _movementStep;

        public FilterParriedDamageSystem(Contexts contexts, IWorld world, CombatCatalog catalog,
            ClaimedAimPoint claimedAimPointDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatAimRayCast combatAimRayCastDependency,
            LookDirection lookDirectionDependency,
            ParryWindowRules parryWindowRulesDependency,
            PlayerInteraction playerInteractionDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency,
            ProjectilePredictionKey projectilePredictionKeyDependency,
            StatusRemover statusRemoverDependency,
            CombatActionStateMachine combatActionStateMachine,
            MovementStep movementStep
        )
        {
            _movementStep = movementStep;
            _combatActionStateMachine = combatActionStateMachine;
            _byTargetThenSourceThenBatch = CompareRequests;
            _claimedAimPoint = claimedAimPointDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatAimRayCast = combatAimRayCastDependency;
            _lookDirection = lookDirectionDependency;
            _parryWindowRules = parryWindowRulesDependency;
            _playerInteraction = playerInteractionDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
            _projectilePredictionKey = projectilePredictionKeyDependency;
            _statusRemover = statusRemoverDependency;
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _guard = new ParryGuard(catalog.Definitions,
                parryWindowRulesDependency: _parryWindowRules,
                statusRemoverDependency: _statusRemover,
                combatActionStateMachine: _combatActionStateMachine
            );
            _projectileParry = new ProjectileParry(_game, world, catalog,
                claimedAimPointDependency: _claimedAimPoint,
                combatAimOriginDependency: _combatAimOrigin,
                combatAimRayCastDependency: _combatAimRayCast,
                lookDirectionDependency: _lookDirection,
                parryWindowRulesDependency: _parryWindowRules,
                playerInteractionDependency: _playerInteraction,
                projectileLaunchCreatorDependency: _projectileLaunchCreator,
                projectilePredictionKeyDependency: _projectilePredictionKey,
                statusRemoverDependency: _statusRemover,
                combatActionStateMachine: _combatActionStateMachine,
                movementStep: _movementStep
            );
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
            uint judgedTick = _parryWindowRules.JudgedTickOf(request, attacker, tick);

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

        private int CompareRequests(GameEntity left, GameEntity right)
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

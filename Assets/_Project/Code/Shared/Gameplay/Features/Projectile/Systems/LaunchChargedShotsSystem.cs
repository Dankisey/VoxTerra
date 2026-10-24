using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Triggers;
using Entitas;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    public sealed class LaunchChargedShotsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const ushort NO_DEFINITION = 0;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly ProjectileFlight _flight;
        private readonly IGroup<GameEntity> _sources;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _sourceBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<ChargedShotCombatEffectData> _firingShots = new List<ChargedShotCombatEffectData>(ProjectilePredictionKey.MAX_PROJECTILES_PER_ACTION);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly ActionStepTiming _actionStepTiming;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly ChargedShots _chargedShots;
        private readonly ClaimedAimPoint _claimedAimPoint;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatInvulnerability _combatInvulnerability;
        private readonly CombatPoseGeometry _combatPoseGeometry;
        private readonly CombatPoseReader _combatPoseReader;
        private readonly LookDirection _lookDirection;
        private readonly ParryWindowRules _parryWindowRules;
        private readonly PlayerInteraction _playerInteraction;
        private readonly ProjectileDamage _projectileDamage;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileImpactEmitter _projectileImpactEmitter;
        private readonly ProjectileLaunchCreator _projectileLaunchCreator;
        private readonly ProjectileMotion _projectileMotion;
        private readonly ProjectilePredictionKey _projectilePredictionKey;
        private readonly StatusRemover _statusRemover;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly MovementStep _movementStep;

        public LaunchChargedShotsSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history,
            ActionCharge actionChargeDependency,
            ActionInputRules actionInputRulesDependency,
            ActionStepTiming actionStepTimingDependency,
            ActionTriggerClock actionTriggerClockDependency,
            ChargedShots chargedShotsDependency,
            ClaimedAimPoint claimedAimPointDependency,
            CombatAimOrigin combatAimOriginDependency,
            CombatAimRayCast combatAimRayCastDependency,
            CombatHitQuery combatHitQueryDependency,
            CombatInvulnerability combatInvulnerabilityDependency,
            CombatPoseGeometry combatPoseGeometryDependency,
            CombatPoseReader combatPoseReaderDependency,
            LookDirection lookDirectionDependency,
            ParryWindowRules parryWindowRulesDependency,
            PlayerInteraction playerInteractionDependency,
            ProjectileDamage projectileDamageDependency,
            ProjectileFall projectileFallDependency,
            ProjectileImpactEmitter projectileImpactEmitterDependency,
            ProjectileLaunchCreator projectileLaunchCreatorDependency,
            ProjectileMotion projectileMotionDependency,
            ProjectilePredictionKey projectilePredictionKeyDependency,
            StatusRemover statusRemoverDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            MovementStep movementStepDependency
        )
        {
            _combatActionStateMachine = combatActionStateMachineDependency;
            _movementStep = movementStepDependency;
            _actionCharge = actionChargeDependency;
            _actionInputRules = actionInputRulesDependency;
            _actionStepTiming = actionStepTimingDependency;
            _actionTriggerClock = actionTriggerClockDependency;
            _chargedShots = chargedShotsDependency;
            _claimedAimPoint = claimedAimPointDependency;
            _combatAimOrigin = combatAimOriginDependency;
            _combatAimRayCast = combatAimRayCastDependency;
            _combatHitQuery = combatHitQueryDependency;
            _combatInvulnerability = combatInvulnerabilityDependency;
            _combatPoseGeometry = combatPoseGeometryDependency;
            _combatPoseReader = combatPoseReaderDependency;
            _lookDirection = lookDirectionDependency;
            _parryWindowRules = parryWindowRulesDependency;
            _playerInteraction = playerInteractionDependency;
            _projectileDamage = projectileDamageDependency;
            _projectileFall = projectileFallDependency;
            _projectileImpactEmitter = projectileImpactEmitterDependency;
            _projectileLaunchCreator = projectileLaunchCreatorDependency;
            _projectileMotion = projectileMotionDependency;
            _projectilePredictionKey = projectilePredictionKeyDependency;
            _statusRemover = statusRemoverDependency;
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _flight = new ProjectileFlight(_game, world, catalog,
                claimedAimPointDependency: _claimedAimPoint,
                combatAimOriginDependency: _combatAimOrigin,
                combatAimRayCastDependency: _combatAimRayCast,
                combatHitQueryDependency: _combatHitQuery,
                combatInvulnerabilityDependency: _combatInvulnerability,
                combatPoseGeometryDependency: _combatPoseGeometry,
                combatPoseReaderDependency: _combatPoseReader,
                lookDirectionDependency: _lookDirection,
                parryWindowRulesDependency: _parryWindowRules,
                playerInteractionDependency: _playerInteraction,
                projectileDamageDependency: _projectileDamage,
                projectileFallDependency: _projectileFall,
                projectileImpactEmitterDependency: _projectileImpactEmitter,
                projectileLaunchCreatorDependency: _projectileLaunchCreator,
                projectileMotionDependency: _projectileMotion,
                projectilePredictionKeyDependency: _projectilePredictionKey,
                statusRemoverDependency: _statusRemover,
                combatActionStateMachine: _combatActionStateMachine,
                movementStep: _movementStep
            );
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Input, GameMatcher.CombatActionState, GameMatcher.CanPerformCombatActions));
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> sources = _sources.GetEntities(_sourceBuffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            sources.Sort(_byNetworkId);
            targets.Sort(_byNetworkId);

            foreach (GameEntity source in sources)
                LaunchIfReleasedThisTick(source, targets, tick);
        }

        private void LaunchIfReleasedThisTick(GameEntity source, List<GameEntity> targets, uint tick)
        {
            CombatActionState action = source.combatActionState.Value;

            if (action.DefinitionId == NO_DEFINITION)
                return;

            CombatActionDefinition definition = _catalog.Definitions.ActionById(action.DefinitionId);
            uint releaseTick = _actionStepTiming.JudgedTickOf(source, tick);

            if (definition == null || CollectFiringShots(definition, action, releaseTick) == 0)
                return;

            if (TryAcceptRelease(source, definition, releaseTick, tick) == false)
                return;

            float charge = _chargedShots.ChargeAtRelease(definition, action);

            for (int ordinal = 0; ordinal < _firingShots.Count; ordinal++)
            {
                ChargedShotCombatEffectData shot = _firingShots[ordinal];
                GameEntity projectile = CreateShot(source, shot, charge, ordinal, releaseTick);
                _flight.CatchUp(projectile, shot.Projectile, targets, _history, releaseTick, tick);
            }
        }

        private int CollectFiringShots(CombatActionDefinition definition, CombatActionState action, uint releaseTick)
        {
            _firingShots.Clear();

            foreach (ActionInstructionData instruction in definition.Instructions)
            {
                bool firesNow = _chargedShots.AreIn(instruction)
                    && _actionTriggerClock.FiresAt(instruction.Trigger, definition, action, releaseTick);

                if (firesNow == false)
                    continue;

                foreach (CombatEffectData effect in instruction.Effects)
                {
                    if (_chargedShots.IsLaunch(effect))
                        _firingShots.Add((ChargedShotCombatEffectData)effect);
                }
            }

            return _firingShots.Count;
        }

        private bool TryAcceptRelease(GameEntity source, CombatActionDefinition definition, uint releaseTick, uint tick)
        {
            CombatActionState action = source.combatActionState.Value;
            bool isFromFuture = releaseTick > tick;
            uint chargeTicks = _actionCharge.TicksAtRelease(_actionInputRules.ChargeOf(definition), action);

            if (isFromFuture || _actionInputRules.IsCancelledOnRelease(definition, chargeTicks))
                return false;

            if (_history == null)
                return true;

            uint sourceNetworkId = source.networkId.Value;
            bool isAccepted = _history.TryAcceptAction(tick, sourceNetworkId, action.ActionInstanceId, releaseTick, action.RequestId);

            if (isAccepted == false)
                return false;

            return _history.TryGetPose(releaseTick, sourceNetworkId, out _);
        }

        private GameEntity CreateShot(GameEntity source, ChargedShotCombatEffectData shot, float charge, int ordinal, uint releaseTick)
        {
            CombatActionState action = source.combatActionState.Value;
            ProjectileDefinition projectileDefinition = shot.Projectile;
            ProjectileLaunch launch = _projectileLaunchCreator.OfChargedShot(
                _world,
                _catalog.Aim,
                shot,
                charge,
                source.position.Value,
                source.capsuleShape.Height,
                source.input.Value
            );
            uint lifetimeEndsAtTick = releaseTick + (uint)projectileDefinition.LifetimeTicks;
            float damageMultiplier = _chargedShots.DamageMultiplierOf(shot, charge);

            GameEntity projectile = _game.CreateEntity();
            projectile.AddPosition(launch.Position);
            projectile.AddVelocity(launch.Velocity);
            projectile.AddProjectile(
                projectileDefinition.Id,
                source.networkId.Value,
                _projectilePredictionKey.OfAction(action.ActionInstanceId, ordinal),
                releaseTick,
                lifetimeEndsAtTick,
                damageMultiplier,
                math.length(launch.Velocity)
            );

            return projectile;
        }
    }
}

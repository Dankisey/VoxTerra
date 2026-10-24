using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using Entitas;
using _Project.Code.Shared.World;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    public sealed class AdvanceProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ProjectileFlight _flight;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _projectileBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly Comparison<GameEntity> _byProjectileKey;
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

        public AdvanceProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog,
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
            _byProjectileKey = CompareProjectiles;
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
            _catalog = catalog;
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
            _projectiles = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Projectile, GameMatcher.Position, GameMatcher.Velocity).NoneOf(GameMatcher.ProjectileResting));
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> projectiles = _projectiles.GetEntities(_projectileBuffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            projectiles.Sort(_byProjectileKey);
            targets.Sort(_byNetworkId);

            foreach (GameEntity projectile in projectiles)
                Advance(projectile, targets, tick);
        }

        private void Advance(GameEntity projectile, List<GameEntity> targets, uint tick)
        {
            if (projectile.isEnabled == false)
                return;

            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(projectile.projectile.DefinitionId);

            if (definition == null)
            {
                projectile.Destroy();

                return;
            }

            _flight.TryFlyAtPresent(projectile, definition, targets, tick);
        }

        private int CompareProjectiles(GameEntity left, GameEntity right)
        {
            ProjectileComponent leftState = left.projectile;
            ProjectileComponent rightState = right.projectile;
            int bySource = leftState.SourceNetworkId.CompareTo(rightState.SourceNetworkId);

            return bySource != 0 ? bySource : leftState.PredictionKey.CompareTo(rightState.PredictionKey);
        }
    }
}

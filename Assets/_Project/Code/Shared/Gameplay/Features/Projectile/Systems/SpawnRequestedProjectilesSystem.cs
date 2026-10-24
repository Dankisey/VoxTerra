using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using Entitas;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.Features.Status;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    public sealed class SpawnRequestedProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const uint NO_SOURCE = 0u;
        private const ushort NO_ACTION_DEFINITION = 0;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly ProjectileFlight _flight;
        private readonly IGroup<GameEntity> _requests;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _requestBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Dictionary<uint, int> _launchedBySource = new Dictionary<uint, int>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byCreation = (left, right) => left.creationIndex.CompareTo(right.creationIndex);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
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

        public SpawnRequestedProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history,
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
            _requests = _game.GetGroup(GameMatcher.ProjectileSpawnRequest);
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            List<GameEntity> requests = _requests.GetEntities(_requestBuffer);

            if (requests.Count == 0)
                return;

            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            requests.Sort(_byCreation);
            targets.Sort(_byNetworkId);
            _launchedBySource.Clear();

            foreach (GameEntity request in requests)
                SpawnIfAimed(request.projectileSpawnRequest, targets, tick);
        }

        private void SpawnIfAimed(ProjectileSpawnRequestComponent request, List<GameEntity> targets, uint tick)
        {
            GameEntity source = request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);
            bool isFromPlayerCommand = IsLaunchedByCommandOf(source, request);
            int ordinal = isFromPlayerCommand ? NextOrdinalOf(request.SourceNetworkId) : 0;
            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(request.DefinitionId);

            if (definition == null)
            {
                Debug.LogError($"Projectile {request.DefinitionId} is missing from the combat catalog");

                return;
            }

            bool hasNoDirection = math.lengthsq(request.Direction) <= math.EPSILON;

            if (hasNoDirection)
                return;

            ProjectileLaunch launch = LaunchOf(source, request, definition);
            uint spawnTick = isFromPlayerCommand && CanCatchUp(request.Tick, tick) ? request.Tick : tick;

            GameEntity projectile = _game.CreateEntity();
            uint predictionKey = isFromPlayerCommand
                ? _projectilePredictionKey.OfAction(source.combatActionState.Value.ActionInstanceId, ordinal)
                : _projectilePredictionKey.Unpredicted(projectile.creationIndex);

            projectile.AddPosition(launch.Position);
            projectile.AddVelocity(launch.Velocity);
            projectile.AddProjectile(
                definition.Id,
                request.SourceNetworkId,
                predictionKey,
                spawnTick,
                spawnTick + (uint)definition.LifetimeTicks,
                math.max(request.DamageMultiplier, 0f),
                math.length(launch.Velocity)
            );

            _flight.CatchUp(projectile, definition, targets, _history, spawnTick, tick);
        }

        private bool IsLaunchedByCommandOf(GameEntity source, ProjectileSpawnRequestComponent request)
        {
            bool hasCommand = source != null && source.hasCombatActionState && source.hasInput;

            if (hasCommand == false)
                return false;

            bool isCombatAction = source.combatActionState.Value.DefinitionId != NO_ACTION_DEFINITION;
            bool isThisCommand = source.input.Value.ClaimedTick == request.Tick;

            return isCombatAction && isThisCommand;
        }

        private int NextOrdinalOf(uint sourceNetworkId)
        {
            _launchedBySource.TryGetValue(sourceNetworkId, out int launched);
            _launchedBySource[sourceNetworkId] = launched + 1;

            return launched;
        }

        private bool CanCatchUp(uint launchTick, uint tick)
        {
            bool isFromFuture = launchTick > tick;

            if (isFromFuture)
                return false;

            return _history == null || _history.CanRewindTo(tick, launchTick);
        }

        private ProjectileLaunch LaunchOf(GameEntity source, ProjectileSpawnRequestComponent request, ProjectileDefinition definition)
        {
            bool hasBody = source != null && source.hasPosition && source.hasCapsuleShape;

            if (hasBody)
            {
                return _projectileLaunchCreator.FromBody(
                    _world,
                    definition,
                    source.position.Value,
                    source.capsuleShape.Height,
                    request.Origin,
                    request.Direction,
                    definition.Speed
                );
            }

            bool hasPosition = source != null && source.hasPosition;
            float3 position = hasPosition ? source.position.Value : request.Origin;

            return _projectileLaunchCreator.Toward(position, request.Origin, request.Direction, definition.Speed);
        }
    }
}

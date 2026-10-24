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

        public SpawnRequestedProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _flight = new ProjectileFlight(_game, world, catalog);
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
                ? ProjectilePredictionKey.OfAction(source.combatActionState.Value.ActionInstanceId, ordinal)
                : ProjectilePredictionKey.Unpredicted(projectile.creationIndex);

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

        private static bool IsLaunchedByCommandOf(GameEntity source, ProjectileSpawnRequestComponent request)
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
                return ProjectileLaunch.FromBody(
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

            return ProjectileLaunch.Toward(position, request.Origin, request.Direction, definition.Speed);
        }
    }
}

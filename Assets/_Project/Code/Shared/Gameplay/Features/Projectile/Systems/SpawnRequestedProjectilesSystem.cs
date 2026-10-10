using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Создаёт снаряд по эффекту <c>SpawnProjectile</c> любого источника.</summary>
    /// <remarks>
    /// Снаряд, выпущенный боевым действием игрока, живёт по тем же правилам, что стрела: рождается
    /// в заявленном тике команды и догоняется до текущего по историческим позам целей, а ключ
    /// берёт от номера запуска действия. Владелец в тот же тик уже показал его у себя той же
    /// формулой (<see cref="ProjectileLaunch"/>), и серверный снаряд его только подтверждает.
    /// Снаряд, выпущенный не командой игрока (например, попаданием другого снаряда), рождается
    /// в текущем тике и получает серверный ключ: предсказывать его некому.
    /// </remarks>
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

        /// <remarks>
        /// Запросы идут в порядке создания: эмиттер создаёт их в порядке инструкций и их эффектов,
        /// и по этому порядку снаряд получает свой номер в действии — тот же, что у владельца.
        /// </remarks>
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

        /// <remarks>Номер снаряда в действии берётся до всех проверок: владелец считает его для каждого снаряда инструкции.</remarks>
        private void SpawnIfAimed(ProjectileSpawnRequestComponent request, List<GameEntity> targets, uint tick)
        {
            GameEntity source = request.SourceNetworkId == NO_SOURCE ? null : _game.GetEntityWithNetworkId(request.SourceNetworkId);
            bool isFromPlayerCommand = IsLaunchedByCommandOf(source, request);
            int ordinal = isFromPlayerCommand ? NextOrdinalOf(request.SourceNetworkId) : 0;
            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(request.DefinitionId);

            if (definition == null)
            {
                Debug.LogError($"Снаряда {request.DefinitionId} нет в боевом каталоге");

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

        /// <summary>Выпустила ли снаряд инструкция боевого действия, сработавшая по команде этого тика.</summary>
        /// <remarks>
        /// Только такой снаряд владелец показал у себя сам, и только ему нужен ключ, который
        /// владелец сможет посчитать. Инструкция выпускает эффекты ровно в тик своей команды.
        /// Рывок боевым действием ещё не стал: номера действия у него нет.
        /// </remarks>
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

        /// <remarks>
        /// Дальше истории назад не отматывается: поз целей там уже нет, и границу держит та же
        /// история, что у стрелы. Без истории (в тестах) отматывается любой прошлый тик.
        /// </remarks>
        private bool CanCatchUp(uint launchTick, uint tick)
        {
            bool isFromFuture = launchTick > tick;

            if (isFromFuture)
                return false;

            return _history == null || _history.CanRewindTo(tick, launchTick);
        }

        /// <summary>Снаряд вылетает со стороны оружия того, кто его выпустил, а не из точки прицела.</summary>
        /// <remarks>
        /// Точку берём у самого источника, а не из запроса: <c>Origin</c> запроса приходит
        /// из targeting способности, и у направленного targeting это точка в нескольких
        /// метрах впереди — брошенный нож рождался бы уже за спиной у цели. Источник без тела
        /// выпускает из своих ступней, а пропавший — из точки запроса.
        /// </remarks>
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

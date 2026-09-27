using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассылает подтверждённые сервером стрелы и отменяет исчезнувшие или отвергнутые.</summary>
    /// <remarks>Полёт и попадание уже посчитаны общими системами: здесь только сообщение наблюдателям.</remarks>
    public sealed class SynchronizeProjectileVisualsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const int SOURCE_KEY_SHIFT = 32;

        private readonly List<GameEntity> _projectileBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _shooterBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<ulong> _currentKeys = new();
        private readonly HashSet<ulong> _knownKeys = new();
        private readonly List<ulong> _removedKeys = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byProjectileKey = CompareProjectileKeys;
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _shooters;

        public SynchronizeProjectileVisualsSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
        {
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _projectiles = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Projectile, GameMatcher.Position, GameMatcher.Velocity));
            _shooters = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.CombatActionState, GameMatcher.Input));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> projectiles = _projectiles.GetEntities(_projectileBuffer);
            List<GameEntity> shooters = _shooters.GetEntities(_shooterBuffer);
            projectiles.Sort(_byProjectileKey);
            shooters.Sort(_byNetworkId);
            _currentKeys.Clear();

            foreach (GameEntity projectile in projectiles)
                AnnounceIfNew(projectile, tick);

            foreach (GameEntity shooter in shooters)
                CancelReleaseWithoutArrow(shooter);

            CancelRemovedProjectiles();
        }

        private void AnnounceIfNew(GameEntity projectile, uint tick)
        {
            ProjectileComponent state = projectile.projectile;
            ulong key = KeyOf(state.SourceNetworkId, state.PredictionKey);
            _currentKeys.Add(key);

            bool isNew = _knownKeys.Add(key);

            if (isNew == false || _objects.TryGetBridge(state.SourceNetworkId, out PlayerNetworkBridge bridge) == false)
                return;

            float gravity = GravityOf(state.DefinitionId);
            float lifetimeSeconds = RemainingSeconds(state.LifetimeEndsAtTick, tick);
            ProjectileVisualMessage message = new(
                state.SourceNetworkId,
                state.PredictionKey,
                state.DefinitionId,
                projectile.position.Value,
                projectile.velocity.Value,
                gravity,
                lifetimeSeconds
            );

            bridge.BroadcastProjectileSpawn(message);
        }

        /// <remarks>
        /// Владелец уже показал стрелу в момент выпуска. Если сервер на этом тике выпуск принял,
        /// а стрелы не создал, предсказанную стрелу надо убрать. Фаза начата в заявленном тике,
        /// поэтому и сравнивается она с заявленным: локальный <c>Tick</c> клиента из другой оси,
        /// и с ним отмена не уходила ни одному клиенту, кроме хоста.
        /// </remarks>
        private void CancelReleaseWithoutArrow(GameEntity shooter)
        {
            CombatActionStateComponent action = shooter.combatActionState;
            uint shooterNetworkId = shooter.networkId.Value;
            bool isBow = action.ActionId == (ushort)CombatActionId.Bow;
            bool isRelease = action.PhaseIndex == (byte)CombatActionPhase.Release;
            bool releasedThisTick = action.PhaseStartedAtTick == shooter.input.Value.ClaimedTick;
            bool hasArrow = _currentKeys.Contains(KeyOf(shooterNetworkId, action.ActionInstanceId));
            bool isReleaseWithoutArrow = isBow && isRelease && releasedThisTick && hasArrow == false;

            if (isReleaseWithoutArrow && _objects.TryGetBridge(shooterNetworkId, out PlayerNetworkBridge bridge))
                bridge.BroadcastProjectileCancel(shooterNetworkId, action.ActionInstanceId);
        }

        private void CancelRemovedProjectiles()
        {
            _removedKeys.Clear();

            foreach (ulong key in _knownKeys)
            {
                if (_currentKeys.Contains(key) == false)
                    _removedKeys.Add(key);
            }

            _removedKeys.Sort();

            foreach (ulong key in _removedKeys)
            {
                uint sourceNetworkId = (uint)(key >> SOURCE_KEY_SHIFT);
                uint predictionKey = (uint)key;

                if (_objects.TryGetBridge(sourceNetworkId, out PlayerNetworkBridge bridge))
                    bridge.BroadcastProjectileCancel(sourceNetworkId, predictionKey);

                _knownKeys.Remove(key);
            }
        }

        private float GravityOf(ushort definitionId)
        {
            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(definitionId);

            return definition?.Gravity ?? 0f;
        }

        private static float RemainingSeconds(uint lifetimeEndsAtTick, uint tick)
        {
            bool isAlive = lifetimeEndsAtTick > tick;

            return isAlive ? (lifetimeEndsAtTick - tick) * SimulationTime.TICK_DELTA : 0f;
        }

        private static int CompareProjectileKeys(GameEntity left, GameEntity right)
        {
            ProjectileComponent leftState = left.projectile;
            ProjectileComponent rightState = right.projectile;
            int bySource = leftState.SourceNetworkId.CompareTo(rightState.SourceNetworkId);

            return bySource != 0 ? bySource : leftState.PredictionKey.CompareTo(rightState.PredictionKey);
        }

        private static ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << SOURCE_KEY_SHIFT) | predictionKey;
        }
    }
}

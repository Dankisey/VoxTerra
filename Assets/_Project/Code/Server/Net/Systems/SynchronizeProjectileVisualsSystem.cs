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
    /// <summary>Рассылает подтверждённые сервером стрелы и отменяет исчезнувшие visual-следы.</summary>
    /// <remarks>
    /// Здесь намеренно нет расчёта полёта, попадания или урона: всё это уже завершилось в
    /// общих системах. Слой только сопоставляет авторитетную сущность с сетевым мостом
    /// владельца и передаёт её производное состояние в presentation.
    /// </remarks>
    public sealed class SynchronizeProjectileVisualsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _releasedBows;
        private readonly List<GameEntity> _projectileBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _releaseBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<ulong> _currentKeys = new HashSet<ulong>();
        private readonly HashSet<ulong> _knownKeys = new HashSet<ulong>();
        private readonly List<ulong> _removedKeys = new List<ulong>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byProjectileKey = CompareProjectileKeys;
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public SynchronizeProjectileVisualsSystem(Contexts contexts, NetworkObjectRegistry objects, CombatCatalog catalog)
        {
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _projectiles = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.Projectile,
                GameMatcher.Position,
                GameMatcher.Velocity));
            _releasedBows = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.CombatActionState));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> projectiles = _projectiles.GetEntities(_projectileBuffer);
            List<GameEntity> releases = _releasedBows.GetEntities(_releaseBuffer);
            projectiles.Sort(_byProjectileKey);
            releases.Sort(_byNetworkId);
            _currentKeys.Clear();

            for (int index = 0; index < projectiles.Count; index++)
                SynchronizeProjectile(projectiles[index]);

            for (int index = 0; index < releases.Count; index++)
                CancelRejectedRelease(releases[index], tick);

            CancelRemovedProjectiles();
        }

        private void SynchronizeProjectile(GameEntity projectile)
        {
            ProjectileComponent state = projectile.projectile;
            ulong key = KeyOf(state.SourceNetworkId, state.PredictionKey);
            _currentKeys.Add(key);

            if (_knownKeys.Add(key) == false)
                return;

            if (_objects.TryGetBridge(state.SourceNetworkId, out PlayerNetworkBridge bridge) == false)
                return;

            ProjectileVisualMessage message = new ProjectileVisualMessage(
                state.SourceNetworkId,
                state.PredictionKey,
                state.DefinitionId,
                projectile.position.Value,
                projectile.velocity.Value,
                GravityOf(state.DefinitionId),
                LifetimeSeconds(state.LifetimeEndsAtTick, (uint)_game.simulationTick.Value));

            bridge.BroadcastProjectileSpawn(message);
        }

        private void CancelRejectedRelease(GameEntity source, uint tick)
        {
            CombatActionStateComponent action = source.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Bow
                || action.PhaseIndex != (byte)CombatActionPhase.Release
                || action.PhaseStartedAtTick != source.input.Value.Tick)
            {
                return;
            }

            ulong key = KeyOf(source.networkId.Value, action.ActionInstanceId);

            if (_currentKeys.Contains(key))
                return;

            if (_objects.TryGetBridge(source.networkId.Value, out PlayerNetworkBridge bridge))
                bridge.BroadcastProjectileCancel(source.networkId.Value, action.ActionInstanceId);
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

            for (int index = 0; index < _removedKeys.Count; index++)
            {
                ulong key = _removedKeys[index];
                uint sourceNetworkId = (uint)(key >> 32);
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

        private static float LifetimeSeconds(uint lifetimeEndsAtTick, uint tick)
        {
            return lifetimeEndsAtTick > tick
                ? (lifetimeEndsAtTick - tick) * SimulationTime.TICK_DELTA
                : 0f;
        }

        private static int CompareProjectileKeys(GameEntity left, GameEntity right)
        {
            ProjectileComponent leftState = left.projectile;
            ProjectileComponent rightState = right.projectile;
            int source = leftState.SourceNetworkId.CompareTo(rightState.SourceNetworkId);

            return source != 0 ? source : leftState.PredictionKey.CompareTo(rightState.PredictionKey);
        }

        private static ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << 32) | predictionKey;
        }
    }
}

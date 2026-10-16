using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using Entitas;
using _Project.Code.Shared.Net.Messages;

namespace _Project.Code.Server.Net.Systems
{
    /// <summary>Рассылает подтверждённые сервером снаряды и отменяет исчезнувшие или отвергнутые.</summary>
    /// <remarks>Полёт и попадание уже посчитаны общими системами: здесь только сообщение наблюдателям.</remarks>
    public sealed class SynchronizeProjectileVisualsSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const int SOURCE_KEY_SHIFT = 32;

        private readonly List<GameEntity> _projectileBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _shooterBuffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly HashSet<ulong> _currentKeys = new();
        private readonly HashSet<ulong> _knownKeys = new();
        private readonly HashSet<ulong> _knownRestingKeys = new();
        private readonly List<ulong> _removedKeys = new(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byProjectileKey = ProjectileVisualMessageBuilder.CompareKeys;
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);
        private readonly GameContext _game;
        private readonly ICombatVisualSender _sender;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _shooters;

        public SynchronizeProjectileVisualsSystem(Contexts contexts, ICombatVisualSender sender, CombatCatalog catalog)
        {
            _game = contexts.game;
            _sender = sender;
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
            {
                AnnounceIfNew(projectile, tick);
                AnnounceRestIfNew(projectile, tick);
            }

            foreach (GameEntity shooter in shooters)
                CancelPredictedWithoutProjectile(shooter);

            CancelRemovedProjectiles();
        }

        private void AnnounceIfNew(GameEntity projectile, uint tick)
        {
            ProjectileComponent state = projectile.projectile;
            ulong key = KeyOf(state.SourceNetworkId, state.PredictionKey);
            _currentKeys.Add(key);

            bool isNew = _knownKeys.Add(key);

            if (isNew == false)
                return;

            ProjectileVisualMessage message = ProjectileVisualMessageBuilder.Build(projectile, _catalog, tick);

            _sender.BroadcastProjectile(message);
        }

        private void AnnounceRestIfNew(GameEntity projectile, uint tick)
        {
            ProjectileComponent state = projectile.projectile;
            ulong key = KeyOf(state.SourceNetworkId, state.PredictionKey);
            bool isKnown = _knownRestingKeys.Contains(key);

            if (isKnown)
                return;

            if (ProjectileVisualMessageBuilder.TryBuildRest(_game, projectile, tick, out ProjectileRestMessage message) == false)
                return;

            _knownRestingKeys.Add(key);
            _sender.RestProjectile(message);
        }

        /// <remarks>
        /// Владелец уже показал снаряды своего действия в тик срабатывания инструкции. Если сервер действие принял,
        /// а снаряда под каким-то из ключей не создал, показанный надо убрать. Тик сравнивается с заявленным:
        /// локальный <c>Tick</c> клиента из другой оси.
        /// </remarks>
        private void CancelPredictedWithoutProjectile(GameEntity shooter)
        {
            CombatActionState action = shooter.combatActionState.Value;
            uint commandTick = shooter.input.Value.ClaimedTick;
            CombatActionDefinition combatAction = _catalog.Definitions.ActionById(action.DefinitionId);
            int projectileCount = ActionProjectiles.CountFiringAt(combatAction, action, commandTick);

            for (int ordinal = 0; ordinal < projectileCount; ordinal++)
                CancelIfMissing(shooter, ProjectilePredictionKey.OfAction(action.ActionInstanceId, ordinal));
        }

        private void CancelIfMissing(GameEntity shooter, uint predictionKey)
        {
            uint shooterNetworkId = shooter.networkId.Value;
            bool hasProjectile = _currentKeys.Contains(KeyOf(shooterNetworkId, predictionKey));

            if (hasProjectile == false)
                _sender.CancelProjectile(new ProjectileCancelMessage(shooterNetworkId, predictionKey));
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

                _sender.CancelProjectile(new ProjectileCancelMessage(sourceNetworkId, predictionKey));

                _knownKeys.Remove(key);
                _knownRestingKeys.Remove(key);
            }
        }

        private static ulong KeyOf(uint sourceNetworkId, uint predictionKey)
        {
            return ((ulong)sourceNetworkId << SOURCE_KEY_SHIFT) | predictionKey;
        }
    }
}

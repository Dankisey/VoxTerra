using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Ability;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net;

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
                CancelPredictedWithoutProjectile(shooter);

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
        /// Владелец уже показал снаряды своего действия в тик команды: стрелу на выпуске,
        /// снаряды способности в начале её активной фазы. Если сервер на этом тике действие
        /// принял, а снаряда под каким-то из этих ключей не создал, показанный надо убрать.
        /// Тик сравнивается с заявленным: локальный <c>Tick</c> клиента из другой оси.
        /// </remarks>
        private void CancelPredictedWithoutProjectile(GameEntity shooter)
        {
            CombatActionStateComponent action = shooter.combatActionState;
            uint commandTick = shooter.input.Value.ClaimedTick;

            if (IsBowReleasedAt(action, commandTick))
            {
                CancelIfMissing(shooter, ProjectilePredictionKey.OfBowArrow(action.ActionInstanceId));

                return;
            }

            AbilityDefinition ability = StartedAbilityOf(shooter, commandTick);
            int projectileCount = AbilityProjectiles.CountOf(ability);

            for (int ordinal = 0; ordinal < projectileCount; ordinal++)
                CancelIfMissing(shooter, ProjectilePredictionKey.OfAction(action.ActionInstanceId, ordinal));
        }

        private static bool IsBowReleasedAt(CombatActionStateComponent action, uint commandTick)
        {
            bool isBow = action.ActionId == (ushort)CombatActionId.Bow;
            bool isRelease = action.PhaseIndex == (byte)CombatActionPhase.Release;
            bool releasedThisTick = action.PhaseStartedAtTick == commandTick;

            return isBow && isRelease && releasedThisTick;
        }

        /// <returns>Способность, чья активная фаза началась командой этого тика, иначе <c>null</c>.</returns>
        private AbilityDefinition StartedAbilityOf(GameEntity shooter, uint commandTick)
        {
            CombatActionStateComponent action = shooter.combatActionState;
            bool isAbility = action.ActionId == (ushort)CombatActionId.Ability;

            if (isAbility == false || shooter.hasAbilityLoadout == false)
                return null;

            AbilityLoadoutComponent loadout = shooter.abilityLoadout;
            AbilitySlots slots = AbilitySlots.FromCatalog(_catalog.Definitions, loadout.AbilityOneId, loadout.AbilityTwoId, loadout.AbilityThreeId);
            AbilityDefinition ability = slots.At(action.ComboIndex);
            bool hasStartedThisTick = ability != null && AbilityRules.ActiveStartTickOf(action.ActionStartedAtTick, ability) == commandTick;

            return hasStartedThisTick ? ability : null;
        }

        private void CancelIfMissing(GameEntity shooter, uint predictionKey)
        {
            uint shooterNetworkId = shooter.networkId.Value;
            bool hasProjectile = _currentKeys.Contains(KeyOf(shooterNetworkId, predictionKey));

            if (hasProjectile == false && _objects.TryGetBridge(shooterNetworkId, out PlayerNetworkBridge bridge))
                bridge.BroadcastProjectileCancel(shooterNetworkId, predictionKey);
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

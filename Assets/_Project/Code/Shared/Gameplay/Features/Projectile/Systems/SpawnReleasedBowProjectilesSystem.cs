using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Создаёт стрелу по единственной команде, которая перевела лук в выпуск.</summary>
    /// <remarks>
    /// Стрела рождается в тике выпуска, заявленном игроком, и догоняется до текущего тика
    /// по историческим позам целей — так попадание считается там, где игрок их видел.
    /// </remarks>
    public sealed class SpawnReleasedBowProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const bool IS_HISTORICALLY_VALIDATED = true;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly IGroup<GameEntity> _sources;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _sourceBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly ProjectileTargetFinder _targetFinder = new ProjectileTargetFinder();
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public SpawnReleasedBowProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _sources = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Input, GameMatcher.CombatActionState).NoneOf(GameMatcher.Dead));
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
                SpawnIfReleasedThisTick(source, targets, tick);
        }

        private void SpawnIfReleasedThisTick(GameEntity source, List<GameEntity> targets, uint tick)
        {
            if (IsReleasedByThisCommand(source) == false)
                return;

            BowWeaponDefinition bow = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);
            ProjectileDefinition arrowDefinition = bow == null ? null : bow.Projectile;

            if (arrowDefinition == null)
                return;

            uint releaseTick = source.input.Value.ClaimedTick;

            if (TryAcceptRelease(source, bow, releaseTick, tick) == false)
                return;

            GameEntity arrow = CreateArrow(source, bow, arrowDefinition, targets, releaseTick);
            FastForward(arrow, arrowDefinition, targets, releaseTick, tick);
        }

        private static bool IsReleasedByThisCommand(GameEntity source)
        {
            CombatActionStateComponent action = source.combatActionState;
            bool isBow = action.ActionId == (ushort)CombatActionId.Bow;
            bool isRelease = action.PhaseIndex == (byte)CombatActionPhase.Release;
            bool hasReleaseStartedThisCommand = action.PhaseStartedAtTick == source.input.Value.ClaimedTick;

            return isBow && isRelease && hasReleaseStartedThisCommand;
        }

        /// <remarks>
        /// Порядок проверок важен: <c>TryAcceptAction</c> запоминает принятое действие,
        /// поэтому зовётся только после того, как выпуск прошёл дешёвые проверки.
        /// </remarks>
        private bool TryAcceptRelease(GameEntity source, BowWeaponDefinition bow, uint releaseTick, uint tick)
        {
            CombatActionStateComponent action = source.combatActionState;
            bool isFromFuture = releaseTick > tick;

            if (isFromFuture || BowMath.IsReleasedEarly(bow, action.ClaimedTick, releaseTick))
                return false;

            if (_history == null)
                return true;

            uint sourceNetworkId = source.networkId.Value;
            bool isAccepted = _history.TryAcceptAction(tick, sourceNetworkId, action.ActionInstanceId, releaseTick, action.RequestId);

            if (isAccepted == false)
                return false;

            return _history.TryGetPose(releaseTick, sourceNetworkId, out _);
        }

        private GameEntity CreateArrow(
            GameEntity source,
            BowWeaponDefinition bow,
            ProjectileDefinition arrowDefinition,
            List<GameEntity> targets,
            uint releaseTick
        )
        {
            CombatActionStateComponent action = source.combatActionState;
            InputCommand input = source.input.Value;
            uint sourceNetworkId = source.networkId.Value;

            float3 feet = SourceFeetAtRelease(source, releaseTick);
            float3 position = ProjectileLaunchPoint.AtChestOf(feet, source.capsuleShape.Height);
            float speed = BowMath.Speed(bow, action.ClaimedTick, releaseTick);
            float lifetimeDistance = speed * arrowDefinition.LifetimeTicks * SimulationTime.TICK_DELTA;
            float maximumDistance = ProjectileAim.SightDistance(speed, arrowDefinition.Gravity, lifetimeDistance);
            float3 aimPoint = ProjectileAim.PointOf(_world, _catalog.Aim, feet, input, maximumDistance, targets, sourceNetworkId);
            float3 velocity = ProjectileAim.VelocityToward(position, aimPoint, speed, arrowDefinition.Gravity);
            uint lifetimeEndsAtTick = releaseTick + (uint)arrowDefinition.LifetimeTicks;
            float damageMultiplier = BowMath.DamageMultiplier(bow, action.ClaimedTick, releaseTick);

            GameEntity arrow = _game.CreateEntity();
            arrow.AddPosition(position);
            arrow.AddVelocity(velocity);
            arrow.AddProjectile(
                arrowDefinition.Id,
                sourceNetworkId,
                action.ActionInstanceId,
                releaseTick,
                lifetimeEndsAtTick,
                damageMultiplier
            );

            return arrow;
        }

        private float3 SourceFeetAtRelease(GameEntity source, uint releaseTick)
        {
            if (_history == null)
                return source.position.Value;

            _history.TryGetPose(releaseTick, source.networkId.Value, out CombatHistoryPose pose);

            return pose.Position;
        }

        private void FastForward(
            GameEntity arrow,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            uint spawnTick,
            uint currentTick
        )
        {
            for (uint tick = spawnTick; tick < currentTick; tick++)
            {
                bool isStillFlying = TryFlyThroughPastTick(arrow, definition, targets, tick);

                if (isStillFlying == false)
                    return;
            }
        }

        /// <returns><c>false</c>, если стрела остановилась и уничтожена.</returns>
        private bool TryFlyThroughPastTick(GameEntity arrow, ProjectileDefinition definition, List<GameEntity> targets, uint tick)
        {
            float3 position = arrow.position.Value;
            float3 velocity = arrow.velocity.Value;
            uint sourceNetworkId = arrow.projectile.SourceNetworkId;
            int substeps = ProjectileMotion.PrepareSubsteps(definition, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                bool hasMovedFreely = ProjectileMotion.TryMoveFreely(_world, ref position, substep, substepDistance);

                if (hasMovedFreely == false)
                {
                    StopSilently(arrow, position, velocity);

                    return false;
                }

                GameEntity target = _targetFinder.FindInPast(position, definition.Radius, sourceNetworkId, targets, _history, tick);

                if (target == null)
                    continue;

                StopWithImpact(arrow, definition, target.networkId.Value, position, velocity);

                return false;
            }

            arrow.ReplacePosition(position);
            arrow.ReplaceVelocity(velocity);

            return true;
        }

        private static void StopSilently(GameEntity arrow, float3 position, float3 velocity)
        {
            arrow.ReplacePosition(position);
            arrow.ReplaceVelocity(velocity);
            arrow.Destroy();
        }

        private void StopWithImpact(GameEntity arrow, ProjectileDefinition definition, uint targetNetworkId, float3 position, float3 velocity)
        {
            arrow.ReplacePosition(position);
            arrow.ReplaceVelocity(velocity);
            ProjectileImpactEmitter.Emit(_game, arrow.projectile, definition, targetNetworkId, position, velocity, IS_HISTORICALLY_VALIDATED);
            arrow.Destroy();
        }
    }
}

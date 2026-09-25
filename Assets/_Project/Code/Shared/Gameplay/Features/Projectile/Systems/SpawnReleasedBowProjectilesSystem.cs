using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Создаёт стрелу по единственной команде, которая перевела лук в выпуск.</summary>
    public sealed class SpawnReleasedBowProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;
        private const float LAUNCH_HEIGHT_RATIO = 0.65f;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly ICombatHistory _history;
        private readonly IGroup<GameEntity> _sources;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public SpawnReleasedBowProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog, ICombatHistory history)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _history = history;
            _sources = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Input,
                GameMatcher.CombatActionState).NoneOf(GameMatcher.Dead));
            _targets = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> sources = _sources.GetEntities(_buffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            sources.Sort(_byNetworkId);
            targets.Sort(_byNetworkId);

            for (int index = 0; index < sources.Count; index++)
                SpawnIfReleasedThisTick(sources[index], targets, tick);
        }

        private void SpawnIfReleasedThisTick(GameEntity source, List<GameEntity> targets, uint tick)
        {
            CombatActionStateComponent action = source.combatActionState;

            if (action.ActionId != (ushort)CombatActionId.Bow
                || action.PhaseIndex != (byte)CombatActionPhase.Release
                || action.PhaseStartedAtTick != source.input.Value.ClaimedTick)
            {
                return;
            }

            BowWeaponDefinition bow = _catalog.Definitions.BowWeaponById((ushort)CombatActionId.Bow);

            if (bow == null)
                return;

            ProjectileDefinition projectileDefinition = bow.Projectile;

            if (projectileDefinition == null)
                return;

            InputCommand input = source.input.Value;
            uint releaseTick = input.ClaimedTick;

            if (releaseTick > tick || BowMath.IsReleasedEarly(bow, action.ClaimedTick, releaseTick))
                return;

            if (_history != null && _history.TryAcceptAction(
                    tick,
                    source.networkId.Value,
                    action.ActionInstanceId,
                    releaseTick,
                    action.RequestId) == false)
            {
                return;
            }

            if (_history != null && _history.TryGetPose(releaseTick, source.networkId.Value, out _) == false)
                return;

            float3 feet = SourceFeetAtRelease(source, releaseTick);
            float3 position = feet + new float3(0f, source.capsuleShape.Height * LAUNCH_HEIGHT_RATIO, 0f);
            float speed = BowMath.Speed(bow, action.ClaimedTick, releaseTick);
            float maximumDistance = ProjectileAim.SightDistance(
                speed,
                projectileDefinition.Gravity,
                speed * projectileDefinition.LifetimeTicks * SimulationTime.TICK_DELTA);
            float3 aimPoint = ProjectileAim.PointOf(
                _world,
                _catalog.Aim,
                feet,
                input,
                maximumDistance,
                targets,
                source.networkId.Value);
            float3 velocity = ProjectileAim.VelocityToward(position, aimPoint, speed, projectileDefinition.Gravity);
            GameEntity projectile = _game.CreateEntity();
            projectile.AddPosition(position);
            projectile.AddVelocity(velocity);
            projectile.AddProjectile(
                projectileDefinition.Id,
                source.networkId.Value,
                action.ActionInstanceId,
                releaseTick,
                releaseTick + (uint)projectileDefinition.LifetimeTicks,
                BowMath.DamageMultiplier(bow, action.ClaimedTick, releaseTick));

            FastForward(projectile, projectileDefinition, targets, releaseTick, tick);
        }

        private float3 SourceFeetAtRelease(GameEntity source, uint releaseTick)
        {
            if (_history == null)
                return source.position.Value;

            _history.TryGetPose(releaseTick, source.networkId.Value, out CombatHistoryPose pose);

            return pose.Position;
        }

        private void FastForward(
            GameEntity projectile,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            uint spawnTick,
            uint currentTick)
        {
            for (uint tick = spawnTick; tick < currentTick; tick++)
            {
                float3 position = projectile.position.Value;
                float3 velocity = projectile.velocity.Value;

                int substeps = ProjectileMotion.PrepareSubsteps(
                    definition,
                    ref velocity,
                    out float3 substep,
                    out float substepDistance);

                for (int index = 0; index < substeps; index++)
                {
                    if (VoxelRaycast.TryFirstSolid(_world, position, substep, substepDistance, out float wallDistance))
                    {
                        position += math.normalizesafe(substep) * wallDistance;
                        projectile.ReplacePosition(position);
                        projectile.ReplaceVelocity(velocity);
                        projectile.Destroy();

                        return;
                    }

                    position += substep;
                    GameEntity target = HistoricalHitTarget(projectile, position, definition.Radius, targets, tick);

                    if (target == null)
                        continue;

                    projectile.ReplacePosition(position);
                    projectile.ReplaceVelocity(velocity);
                    EmitImpactEffects(projectile.projectile, definition, target.networkId.Value, position, velocity);
                    projectile.Destroy();

                    return;
                }

                projectile.ReplacePosition(position);
                projectile.ReplaceVelocity(velocity);
            }
        }

        private GameEntity HistoricalHitTarget(
            GameEntity projectile,
            float3 position,
            float radius,
            List<GameEntity> targets,
            uint tick)
        {
            CombatHitShape projectileShape = new CombatHitShape(
                CombatHitShapeType.Sphere,
                position,
                0f,
                radius,
                0f,
                0f,
                0,
                1f);

            for (int index = 0; index < targets.Count; index++)
            {
                GameEntity target = targets[index];

                if (target.networkId.Value == projectile.projectile.SourceNetworkId)
                    continue;

                CombatHistoryPose pose;

                if (_history != null)
                {
                    if (_history.TryGetPose(tick, target.networkId.Value, out pose) == false
                        || pose.IsAlive == false
                        || pose.IsInvulnerable)
                    {
                        continue;
                    }
                }
                else
                {
                    pose = new CombatHistoryPose
                    {
                        Position = target.position.Value,
                        Radius = target.capsuleShape.Radius,
                        Height = target.capsuleShape.Height,
                        IsAlive = true
                    };
                }

                _targetZones.Clear();
                _targetZones.Add(CombatHitShape.Capsule(pose.Position, pose.Radius, pose.Height, 0, 1f));

                if (CombatHitQuery.TryHit(projectileShape, new HitboxPose(target.networkId.Value, _targetZones), out _))
                    return target;
            }

            return null;
        }

        /// <summary>Эффекты попадания при догоне: историческая проверка уже пройдена позами.</summary>
        private void EmitImpactEffects(
            ProjectileComponent projectile,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity)
        {
            CombatEffectContext context = new CombatEffectContext(
                projectile.SourceNetworkId,
                CombatSourceKind.Projectile,
                projectile.DefinitionId,
                CombatEffectEmitter.NextBatchId(_game),
                projectile.SpawnTick,
                projectile.DamageMultiplier,
                position,
                math.normalizesafe(velocity),
                true);

            CombatEffectEmitter.Emit(_game, definition.ImpactEffects, context, targetNetworkId);
        }
    }
}

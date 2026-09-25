using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatEffects;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Двигает стрелы, находит первую живую цель и передаёт урон общему pipeline.</summary>
    public sealed class AdvanceProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        /// <summary>Попадание без цели: снаряд ткнулся в землю или в стену.</summary>
        private const uint NO_TARGET = 0u;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _projectileBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<CombatHitShape> _targetZones = new List<CombatHitShape>(1);
        private readonly Comparison<GameEntity> _byNetworkId =
            (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public AdvanceProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _projectiles = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Projectile, GameMatcher.Position, GameMatcher.Velocity));
            _targets = _game.GetGroup(GameMatcher.AllOf(
                GameMatcher.NetworkId,
                GameMatcher.Position,
                GameMatcher.CapsuleShape,
                GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> projectiles = _projectiles.GetEntities(_projectileBuffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            targets.Sort(_byNetworkId);

            for (int index = 0; index < projectiles.Count; index++)
                Advance(projectiles[index], targets, tick);
        }

        private void Advance(GameEntity projectile, List<GameEntity> targets, uint tick)
        {
            ProjectileComponent state = projectile.projectile;

            if (tick >= state.LifetimeEndsAtTick)
            {
                projectile.Destroy();

                return;
            }

            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(state.DefinitionId);

            if (definition == null)
            {
                projectile.Destroy();

                return;
            }

            float3 position = projectile.position.Value;
            float3 velocity = projectile.velocity.Value;

            int substeps = ProjectileMotion.PrepareSubsteps(definition, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                if (VoxelRaycast.TryFirstSolid(_world, position, substep, substepDistance, out float wallDistance))
                {
                    position += math.normalizesafe(substep) * wallDistance;
                    projectile.ReplacePosition(position);
                    projectile.ReplaceVelocity(velocity);
                    EmitImpactEffects(state, definition, NO_TARGET, position, velocity, false);
                    projectile.Destroy();

                    return;
                }

                position += substep;

                if (definition.HitsCharacters == false)
                    continue;

                GameEntity target = FirstHitTarget(position, definition.Radius, state.SourceNetworkId, targets);

                if (target == null)
                    continue;

                projectile.ReplacePosition(position);
                projectile.ReplaceVelocity(velocity);
                EmitImpactEffects(state, definition, target.networkId.Value, position, velocity, false);
                projectile.Destroy();

                return;
            }

            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
        }

        private GameEntity FirstHitTarget(float3 position, float radius, uint sourceNetworkId, List<GameEntity> targets)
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

                if (target.networkId.Value == sourceNetworkId)
                    continue;

                _targetZones.Clear();
                _targetZones.Add(CombatHitShape.Capsule(
                    target.position.Value,
                    target.capsuleShape.Radius,
                    target.capsuleShape.Height,
                    0,
                    1f));

                if (CombatHitQuery.TryHit(projectileShape, new HitboxPose(target.networkId.Value, _targetZones), out _))
                    return target;
            }

            return null;
        }

        /// <summary>
        /// Отдаёт эффекты попадания общему эмиттеру вместе с силой натяжения.
        /// </summary>
        /// <remarks>
        /// <b>Цель может отсутствовать, и это законный случай.</b> Снаряд, ткнувшийся в землю
        /// или в стену, зовёт то же самое с <see cref="NO_TARGET"/>: эффекты, которым цель
        /// не нужна, — постановка зоны и выпуск другого снаряда — отрабатывают, а урон
        /// и статусы просто не находят, на кого лечь. На этом стоит ловушка: она летит
        /// обычным снарядом и превращается в зону там, где упала.
        ///
        /// Срок жизни этого пути не касается: снаряд, истёкший в воздухе, исчезает молча.
        /// Иначе ловушка, кинутая с обрыва, ставила бы зону посреди воздуха.
        /// </remarks>
        private void EmitImpactEffects(
            ProjectileComponent projectile,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity,
            bool isHistoricallyValidated)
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
                isHistoricallyValidated);

            CombatEffectEmitter.Emit(_game, definition.ImpactEffects, context, targetNetworkId);
        }
    }
}

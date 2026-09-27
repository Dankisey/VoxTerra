using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Двигает снаряды, находит первую живую цель и передаёт попадание общему конвейеру эффектов.</summary>
    public sealed class AdvanceProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;
        private const bool IS_HISTORICALLY_VALIDATED = false;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalog _catalog;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _projectileBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly ProjectileTargetFinder _targetFinder = new ProjectileTargetFinder();
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public AdvanceProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _world = world;
            _catalog = catalog;
            _projectiles = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Projectile, GameMatcher.Position, GameMatcher.Velocity));
            _targets = _game.GetGroup(GameMatcher.AllOf(GameMatcher.NetworkId, GameMatcher.Position, GameMatcher.CapsuleShape, GameMatcher.Health).NoneOf(GameMatcher.Dead));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> projectiles = _projectiles.GetEntities(_projectileBuffer);
            List<GameEntity> targets = _targets.GetEntities(_targetBuffer);
            targets.Sort(_byNetworkId);

            foreach (GameEntity projectile in projectiles)
                Advance(projectile, targets, tick);
        }

        private void Advance(GameEntity projectile, List<GameEntity> targets, uint tick)
        {
            ProjectileComponent state = projectile.projectile;
            bool isExpired = tick >= state.LifetimeEndsAtTick;

            if (isExpired)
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

            FlyOneTick(projectile, state, definition, targets);
        }

        private void FlyOneTick(GameEntity projectile, ProjectileComponent state, ProjectileDefinition definition, List<GameEntity> targets)
        {
            float3 position = projectile.position.Value;
            float3 velocity = projectile.velocity.Value;
            int substeps = ProjectileMotion.PrepareSubsteps(definition, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                bool hasMovedFreely = ProjectileMotion.TryMoveFreely(_world, ref position, substep, substepDistance);

                if (hasMovedFreely == false)
                {
                    StopWithImpact(projectile, state, definition, ProjectileImpactEmitter.NO_TARGET, position, velocity);

                    return;
                }

                if (definition.HitsCharacters == false)
                    continue;

                GameEntity target = _targetFinder.FindAtPresent(position, definition.Radius, state.SourceNetworkId, targets);

                if (target == null)
                    continue;

                StopWithImpact(projectile, state, definition, target.networkId.Value, position, velocity);

                return;
            }

            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
        }

        private void StopWithImpact(
            GameEntity projectile,
            ProjectileComponent state,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity
        )
        {
            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
            ProjectileImpactEmitter.Emit(_game, state, definition, targetNetworkId, position, velocity, IS_HISTORICALLY_VALIDATED);
            projectile.Destroy();
        }
    }
}

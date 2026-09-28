using System;
using System.Collections.Generic;
using Entitas;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    /// <summary>Двигает снаряды, находит первую живую цель и передаёт попадание общему конвейеру эффектов.</summary>
    /// <remarks>Шаг полёта общий с догоном прошлых тиков — <see cref="ProjectileFlight"/>.</remarks>
    public sealed class AdvanceProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_BUFFER_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly CombatCatalog _catalog;
        private readonly ProjectileFlight _flight;
        private readonly IGroup<GameEntity> _projectiles;
        private readonly IGroup<GameEntity> _targets;
        private readonly List<GameEntity> _projectileBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly List<GameEntity> _targetBuffer = new List<GameEntity>(INITIAL_BUFFER_CAPACITY);
        private readonly Comparison<GameEntity> _byNetworkId = (left, right) => left.networkId.Value.CompareTo(right.networkId.Value);

        public AdvanceProjectilesSystem(Contexts contexts, IWorld world, CombatCatalog catalog)
        {
            _game = contexts.game;
            _catalog = catalog;
            _flight = new ProjectileFlight(_game, world, catalog);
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
            if (projectile.isEnabled == false)
                return;

            ProjectileDefinition definition = _catalog.Definitions.ProjectileById(projectile.projectile.DefinitionId);

            if (definition == null)
            {
                projectile.Destroy();

                return;
            }

            _flight.TryFlyAtPresent(projectile, definition, targets, tick);
        }
    }
}

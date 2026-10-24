using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Health;
using Entitas;

namespace _Project.Code.Shared.Gameplay.Features.Projectile.Systems
{
    public sealed class ExpireRestingProjectilesSystem : IExecuteSystem
    {
        private const int INITIAL_CAPACITY = 32;

        private readonly GameContext _game;
        private readonly CombatCatalogData _definitions;
        private readonly IGroup<GameEntity> _resting;
        private readonly List<GameEntity> _buffer = new List<GameEntity>(INITIAL_CAPACITY);
        private readonly Dictionary<uint, int> _bodyCounts = new Dictionary<uint, int>(INITIAL_CAPACITY);
        private readonly Comparison<GameEntity> _newestFirst;
        private readonly LivingEntityFinder _livingEntityFinder;

        public ExpireRestingProjectilesSystem(Contexts contexts, CombatCatalog catalog, LivingEntityFinder livingEntityFinderDependency)
        {
            _newestFirst = CompareNewestFirst;
            _livingEntityFinder = livingEntityFinderDependency;
            _game = contexts.game;
            _definitions = catalog.Definitions;
            _resting = _game.GetGroup(GameMatcher.AllOf(GameMatcher.Projectile, GameMatcher.ProjectileResting));
        }

        public void Execute()
        {
            uint tick = (uint)_game.simulationTick.Value;
            List<GameEntity> projectiles = _resting.GetEntities(_buffer);
            projectiles.Sort(_newestFirst);
            _bodyCounts.Clear();

            foreach (GameEntity projectile in projectiles)
                Finish(projectile, tick);
        }

        private void Finish(GameEntity projectile, uint tick)
        {
            ProjectileDefinition definition = _definitions.ProjectileById(projectile.projectile.DefinitionId);
            ProjectileRestingComponent rest = projectile.projectileResting;
            bool isExpired = definition == null || definition.RestTicks == 0 || tick >= rest.UntilTick;
            bool hasLostSurface = rest.SurfaceNetworkId != 0u && _livingEntityFinder.Find(_game, rest.SurfaceNetworkId) == null;

            if (isExpired || hasLostSurface || IsOverBodyLimit(rest.SurfaceNetworkId, definition))
            {
                projectile.Destroy();

                return;
            }

            if (projectile.hasProjectileImpact)
                projectile.RemoveProjectileImpact();
        }

        private bool IsOverBodyLimit(uint surfaceNetworkId, ProjectileDefinition definition)
        {
            if (surfaceNetworkId == 0u)
                return false;

            _bodyCounts.TryGetValue(surfaceNetworkId, out int count);
            _bodyCounts[surfaceNetworkId] = count + 1;

            return count >= definition.MaxRestingOnBody;
        }

        private int CompareNewestFirst(GameEntity left, GameEntity right)
        {
            int byTime = right.projectileResting.UntilTick.CompareTo(left.projectileResting.UntilTick);

            if (byTime != 0)
                return byTime;

            uint leftContact = left.hasProjectileImpact ? left.projectileImpact.Value : 0u;
            uint rightContact = right.hasProjectileImpact ? right.projectileImpact.Value : 0u;
            int byContact = rightContact.CompareTo(leftContact);

            if (byContact != 0)
                return byContact;

            int bySource = left.projectile.SourceNetworkId.CompareTo(right.projectile.SourceNetworkId);

            return bySource != 0 ? bySource : right.projectile.PredictionKey.CompareTo(left.projectile.PredictionKey);
        }
    }
}

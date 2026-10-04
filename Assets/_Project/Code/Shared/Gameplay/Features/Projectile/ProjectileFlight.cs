using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Один тик полёта снаряда — одинаковый в живом полёте и в догоне прошлых тиков.</summary>
    /// <remarks>
    /// Раньше догон стрелы жил своей копией шага и разошёлся с живым полётом: в блоке гас молча,
    /// не смотрел на <c>HitsCharacters</c>, а неуязвимость проверял только сам. Теперь разница
    /// между путями одна — чьи позы спрашивать: нынешние или из истории на тот тик.
    /// Попадание по исторической позе помечается проверенным: фильтр неуязвимости текущего тика
    /// его уже не касается, неуязвимость того тика учтена при поиске цели.
    /// </remarks>
    public sealed class ProjectileFlight
    {
        private const bool IS_HISTORICALLY_VALIDATED = true;
        private const bool IS_PRESENT_HIT = false;

        private readonly GameContext _game;
        private readonly IWorld _world;
        private readonly CombatCatalogData _definitions;
        private readonly ProjectileTargetFinder _targetFinder;

        public ProjectileFlight(GameContext game, IWorld world, CombatCatalog catalog)
        {
            _game = game;
            _world = world;
            _definitions = catalog.Definitions;
            _targetFinder = new ProjectileTargetFinder(catalog.Definitions);
        }

        /// <returns><c>false</c>, если снаряд остановился или истёк и уничтожен.</returns>
        public bool TryFlyAtPresent(GameEntity projectile, ProjectileDefinition definition, List<GameEntity> targets, uint tick)
        {
            return TryFly(projectile, definition, targets, null, tick, IS_PRESENT_HIT);
        }

        /// <summary>Доматывает снаряд, рождённый в прошлом тике, до текущего — по позам целей из истории.</summary>
        /// <remarks>Без истории (в тестах) цели берутся в нынешнем положении.</remarks>
        public void CatchUp(
            GameEntity projectile,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            ICombatHistory history,
            uint fromTick,
            uint currentTick
        )
        {
            for (uint tick = fromTick; tick < currentTick; tick++)
            {
                bool isStillFlying = TryFly(projectile, definition, targets, history, tick, IS_HISTORICALLY_VALIDATED);

                if (isStillFlying == false)
                    return;
            }
        }

        private bool TryFly(
            GameEntity projectile,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick,
            bool isHistoricallyValidated
        )
        {
            bool isExpired = tick >= projectile.projectile.LifetimeEndsAtTick;

            if (isExpired)
            {
                projectile.Destroy();

                return false;
            }

            float3 position = projectile.position.Value;
            float3 velocity = projectile.velocity.Value;
            bool isInWater = ProjectileMotion.IsInWater(_world, position);
            int substeps = ProjectileMotion.PrepareSubsteps(definition, isInWater, ref velocity, out float3 substep, out float substepDistance);

            for (int index = 0; index < substeps; index++)
            {
                bool hasMovedFreely = ProjectileMotion.TryMoveFreely(_world, ref position, substep, substepDistance);

                if (hasMovedFreely == false)
                {
                    StopWithImpact(projectile, definition, ProjectileImpactEmitter.NO_TARGET, position, velocity, isHistoricallyValidated);

                    return false;
                }

                ProjectileMotion.SlowDownOnEnteringWater(_world, definition, position, ref isInWater, ref velocity, ref substep, ref substepDistance);

                if (definition.HitsCharacters == false)
                    continue;

                GameEntity target = FindTarget(projectile, definition, position, targets, history, tick);

                if (target == null)
                    continue;

                StopWithImpact(projectile, definition, target.networkId.Value, position, velocity, isHistoricallyValidated);

                return false;
            }

            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);

            return true;
        }

        private GameEntity FindTarget(
            GameEntity projectile,
            ProjectileDefinition definition,
            float3 position,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick
        )
        {
            uint sourceNetworkId = projectile.projectile.SourceNetworkId;
            bool isPresent = history == null;

            return isPresent
                ? _targetFinder.FindAtPresent(position, definition.Radius, sourceNetworkId, targets, tick)
                : _targetFinder.FindInPast(position, definition.Radius, sourceNetworkId, targets, history, tick);
        }

        private void StopWithImpact(
            GameEntity projectile,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity,
            bool isHistoricallyValidated
        )
        {
            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
            float damageMultiplier = projectile.projectile.DamageMultiplier * ProjectileMotion.DamageShareAt(_world, definition, position);
            ProjectileImpactEmitter.Emit(
                _game,
                _definitions,
                projectile.projectile,
                damageMultiplier,
                definition,
                targetNetworkId,
                position,
                velocity,
                isHistoricallyValidated
            );
            projectile.Destroy();
        }
    }
}

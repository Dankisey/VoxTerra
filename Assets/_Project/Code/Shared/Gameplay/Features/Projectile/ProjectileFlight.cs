using System.Collections.Generic;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Один тик полёта снаряда — одинаковый в живом полёте и в догоне прошлых тиков.</summary>
    /// <remarks>
    /// Попадание судится по отрезку каждого подшага (<see cref="CombatHitQuery.TrySweepSphere"/>), обрезанному
    /// первой стеной: что раньше на пути — тело или блок, то и остановило снаряд.
    ///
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
        private readonly ProjectileParry _parry;

        public ProjectileFlight(GameContext game, IWorld world, CombatCatalog catalog)
        {
            _game = game;
            _world = world;
            _definitions = catalog.Definitions;
            _targetFinder = new ProjectileTargetFinder(catalog.Definitions);
            _parry = new ProjectileParry(game, world, catalog);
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
            bool isFalling = ProjectileFall.IsFallingAt(definition, projectile, tick, isInWater);
            int substeps = ProjectileMotion.BeginSubsteps(definition, isInWater, isFalling, ref velocity, out float substepTicks);

            for (int index = 0; index < substeps; index++)
            {
                float3 substep = ProjectileMotion.CalculateSubstep(_world, position, definition, ref velocity, substepTicks);
                float substepDistance = math.length(substep);
                float3 start = position;
                bool hasMovedFreely = ProjectileMotion.TryMoveFreely(_world, ref position, substep, substepDistance);

                // Отрезок уже обрезан стеной: тело до неё судится раньше блока, за ней — не задевается.
                ProjectileHit hit = default(ProjectileHit);
                bool hasHitBody = definition.HitsCharacters
                    && TryFindTarget(projectile, definition, start, position, targets, history, tick, out hit);

                if (hasHitBody)
                {
                    if (_parry.TryReflect(projectile, hit.Target, definition, hit.ContactPoint, velocity))
                        return false;

                    StopWithImpact(projectile, definition, hit.Target.networkId.Value, hit.ContactPoint, velocity, hit.TargetPose, isHistoricallyValidated);

                    return false;
                }

                if (hasMovedFreely == false)
                {
                    StopWithImpact(projectile, definition, ProjectileImpactEmitter.NO_TARGET, position, velocity, RigidTransform.identity, isHistoricallyValidated);

                    return false;
                }
            }

            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);

            return true;
        }

        private bool TryFindTarget(
            GameEntity projectile,
            ProjectileDefinition definition,
            float3 start,
            float3 end,
            List<GameEntity> targets,
            ICombatHistory history,
            uint tick,
            out ProjectileHit hit
        )
        {
            uint sourceNetworkId = projectile.projectile.SourceNetworkId;
            bool isPresent = history == null;

            return isPresent
                ? _targetFinder.TryFindAtPresent(start, end, definition.Radius, sourceNetworkId, targets, tick, out hit)
                : _targetFinder.TryFindInPast(start, end, definition.Radius, sourceNetworkId, targets, history, tick, out hit);
        }

        /// <param name="surfacePose">Поза задетого тела, по которой судили попадание; у блока — начало мира.</param>
        /// <remarks>
        /// Якорь стрелы считается от позы, в которую она попала, а не от нынешней: в догоне цель уже ушла
        /// из исторической позы, и стрела оказывалась в метре от волка, шагнувшего на блок.
        /// </remarks>
        private void StopWithImpact(
            GameEntity projectile,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity,
            RigidTransform surfacePose,
            bool isHistoricallyValidated
        )
        {
            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
            float speedShare = ProjectileDamage.SpeedShareOf(projectile.projectile.LaunchSpeed, velocity);
            float damageMultiplier = projectile.projectile.DamageMultiplier * speedShare;
            uint batchId = ProjectileImpactEmitter.Emit(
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

            projectile.AddProjectileImpact(batchId);

            uint tick = (uint)_game.simulationTick.Value;
            quaternion inverse = math.inverse(surfacePose.rot);
            float3 localPosition = math.mul(inverse, position - surfacePose.pos);
            float3 localDirection = math.mul(inverse, math.normalizesafe(velocity, new float3(0f, 0f, 1f)));
            projectile.AddProjectileResting(tick + (uint)definition.RestTicks, targetNetworkId, localPosition, localDirection);
        }
    }
}

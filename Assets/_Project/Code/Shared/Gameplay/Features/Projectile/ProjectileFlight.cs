using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Один тик полёта снаряда — одинаковый в живом полёте и в догоне прошлых тиков.</summary>
    /// <remarks>
    /// Попадание по исторической позе помечается проверенным: фильтр неуязвимости текущего тика
    /// его уже не касается, неуязвимость того тика учтена при поиске цели.
    /// </remarks>
    public sealed class ProjectileFlight
    {
        private const bool IS_HISTORICALLY_VALIDATED = true;
        private const bool IS_PRESENT_HIT = false;

        /// <summary>Блок не тело: у него нет зон, урон снаряда без надбавки.</summary>
        private const float NO_ZONE_BONUS = 1f;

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
            return TryFly(projectile, definition, targets, CombatPoseTime.AtPresent(tick), IS_PRESENT_HIT);
        }

        /// <summary>Доматывает снаряд, рождённый в прошлом тике, до текущего — по позам целей из истории.</summary>
        /// <remarks>Без исторической позы полёт по миру продолжается, но нынешние тела не подменяют прошлые.</remarks>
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
                CombatPoseTime time = CombatPoseTime.AtTick(history, currentTick, tick);
                bool isStillFlying = TryFly(projectile, definition, targets, time, IS_HISTORICALLY_VALIDATED);

                if (isStillFlying == false)
                    return;
            }
        }

        private bool TryFly(
            GameEntity projectile,
            ProjectileDefinition definition,
            List<GameEntity> targets,
            CombatPoseTime time,
            bool isHistoricallyValidated
        )
        {
            uint tick = time.Tick;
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
                    && TryFindTarget(projectile, definition, start, position, targets, time, out hit);

                if (hasHitBody)
                {
                    if (_parry.TryReflect(projectile, hit.Target, definition, hit.ContactPoint, velocity))
                        return false;

                    StopWithImpact(projectile, definition, hit.Target.networkId.Value, hit.ContactPoint, velocity, hit.TargetPose, hit.ZoneDamageMultiplier, isHistoricallyValidated);

                    return false;
                }

                if (hasMovedFreely == false)
                {
                    StopWithImpact(projectile, definition, ProjectileImpactEmitter.NO_TARGET, position, velocity, RigidTransform.identity, NO_ZONE_BONUS, isHistoricallyValidated);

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
            CombatPoseTime time,
            out ProjectileHit hit
        )
        {
            uint sourceNetworkId = projectile.projectile.SourceNetworkId;

            return time.IsPresent
                ? _targetFinder.TryFindAtPresent(start, end, definition.Radius, sourceNetworkId, targets, time.Tick, out hit)
                : _targetFinder.TryFindInPast(start, end, definition.Radius, sourceNetworkId, targets, time.History, time.ServerTick, time.Tick, out hit);
        }

        /// <param name="surfacePose">Поза задетого тела, по которой судили попадание; у блока — начало мира.</param>
        /// <remarks>Якорь стрелы считается от позы, в которую она попала: в догоне цель уже ушла из исторической позы.</remarks>
        private void StopWithImpact(
            GameEntity projectile,
            ProjectileDefinition definition,
            uint targetNetworkId,
            float3 position,
            float3 velocity,
            RigidTransform surfacePose,
            float zoneDamageMultiplier,
            bool isHistoricallyValidated
        )
        {
            projectile.ReplacePosition(position);
            projectile.ReplaceVelocity(velocity);
            float speedShare = ProjectileDamage.SpeedShareOf(projectile.projectile.LaunchSpeed, velocity);
            float damageMultiplier = projectile.projectile.DamageMultiplier * speedShare * zoneDamageMultiplier;
            uint batchId = ProjectileImpactEmitter.Emit(
                _game,
                _definitions,
                projectile.projectile,
                damageMultiplier,
                definition,
                targetNetworkId,
                position,
                velocity,
                isHistoricallyValidated,
                BodyHitbox.IsWeakSpot(zoneDamageMultiplier)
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

using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    /// <summary>Упреждение по нынешней скорости цели и времени общей баллистической дуги.</summary>
    /// <remarks>
    /// Время полёта считается от той же стороны лука, откуда стрела уйдёт (<see cref="ProjectileLaunchPoint.Of"/>):
    /// от груди оно короче на долю тика, и на высокой или дальней цели упреждение промахивалось бы на сантиметры.
    /// </remarks>
    public static class ProjectileLeadAim
    {
        private const int INTERCEPT_ITERATIONS = 8;
        private const float MIN_SPEED = 0.0001f;

        /// <summary>Упреждение от середины торса цели.</summary>
        public static float3 PointOf(IWorld world, GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting)
        {
            BodyHitbox hitbox = BodyHitboxFinder.Of(target);
            quaternion rotation = target.hasRotation ? target.rotation.Value : quaternion.identity;

            return PointFrom(world, shooter, target, targeting, hitbox.CenterOf(target.position.Value, rotation));
        }

        /// <summary>Упреждение от выбранной точки на теле цели: она движется вместе с целью.</summary>
        public static float3 PointFrom(IWorld world, GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting, float3 center)
        {
            float height = shooter.hasCapsuleShape ? shooter.capsuleShape.Height : 0f;
            float3 feet = shooter.position.Value;
            float3 chest = ProjectileLaunchPoint.AtChestOf(feet, height);
            ProjectileDefinition projectile = targeting.Projectile;
            float3 launch = ProjectileLaunchPoint.Of(world, projectile, feet, height, center - chest);
            float3 velocity = target.hasVelocity ? target.velocity.Value : float3.zero;
            float maximumSeconds = math.min(targeting.MaxLeadTicks, projectile.LifetimeTicks) * SimulationTime.TICK_DELTA;
            bool canLead = projectile.Speed > MIN_SPEED && targeting.LeadShare > 0f && maximumSeconds > 0f && math.lengthsq(velocity) > 0f;

            if (canLead == false)
                return center;

            float flightSeconds = math.distance(launch, center) / projectile.Speed;
            float3 point = center;

            // Будущая точка меняет саму дальность и дугу. Ограниченное уточнение не требует поиска по миру.
            for (int iteration = 0; iteration < INTERCEPT_ITERATIONS; iteration++)
            {
                float leadSeconds = math.min(flightSeconds * targeting.LeadShare, maximumSeconds);
                point = center + velocity * leadSeconds;
                flightSeconds = FlightSecondsOf(launch, point, projectile);
            }

            return point;
        }

        private static float FlightSecondsOf(float3 launch, float3 point, ProjectileDefinition projectile)
        {
            return ProjectileArcAim.FlightSecondsTo(launch, point, projectile);
        }
    }
}

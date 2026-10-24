using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileLeadAim
    {
        private const int INTERCEPT_ITERATIONS = 8;
        private const float MIN_SPEED = 0.0001f;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly ProjectileArcAim _projectileArcAim;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;

        public ProjectileLeadAim(
            BodyHitboxFinder bodyHitboxFinderDependency,
            ProjectileArcAim projectileArcAimDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency
        )
        {
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _projectileArcAim = projectileArcAimDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
        }

        public float3 PointOf(IWorld world, GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting)
        {
            BodyHitbox hitbox = _bodyHitboxFinder.Of(target);
            quaternion rotation = target.hasRotation ? target.rotation.Value : quaternion.identity;

            return PointFrom(world, shooter, target, targeting, hitbox.CenterOf(target.position.Value, rotation));
        }

        public float3 PointFrom(IWorld world, GameEntity shooter, GameEntity target, TrackedProjectileCombatTargetingData targeting, float3 center)
        {
            float height = shooter.hasCapsuleShape ? shooter.capsuleShape.Height : 0f;
            float3 feet = shooter.position.Value;
            float3 chest = _projectileLaunchPoint.AtChestOf(feet, height);
            ProjectileDefinition projectile = targeting.Projectile;
            float3 launch = _projectileLaunchPoint.Of(world, projectile, feet, height, center - chest);
            float3 velocity = target.hasVelocity ? target.velocity.Value : float3.zero;
            float maximumSeconds = math.min(targeting.MaxLeadTicks, projectile.LifetimeTicks) * SimulationTime.TICK_DELTA;
            bool canLead = projectile.Speed > MIN_SPEED && targeting.LeadShare > 0f && maximumSeconds > 0f && math.lengthsq(velocity) > 0f;

            if (canLead == false)
                return center;

            float flightSeconds = math.distance(launch, center) / projectile.Speed;
            float3 point = center;

            for (int iteration = 0; iteration < INTERCEPT_ITERATIONS; iteration++)
            {
                float leadSeconds = math.min(flightSeconds * targeting.LeadShare, maximumSeconds);
                point = center + velocity * leadSeconds;
                flightSeconds = FlightSecondsOf(launch, point, projectile);
            }

            return point;
        }

        private float FlightSecondsOf(float3 launch, float3 point, ProjectileDefinition projectile)
        {
            return _projectileArcAim.FlightSecondsTo(launch, point, projectile);
        }
    }
}

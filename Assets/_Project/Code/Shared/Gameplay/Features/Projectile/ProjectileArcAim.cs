using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ProjectileArcAim
    {
        private const int LAUNCH_ITERATIONS = 4;
        private const int LIFT_ITERATIONS = 8;
        private const float MIN_DISTANCE = 0.0001f;

        private const float MAX_LIFT_SHARE = 1f;
        private readonly ProjectileFall _projectileFall;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;

        public ProjectileArcAim(ProjectileFall projectileFallDependency, ProjectileLaunchPoint projectileLaunchPointDependency)
        {
            _projectileFall = projectileFallDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
        }

        public float3 PointFor(IWorld world, ProjectileDefinition projectile, float3 feet, float bodyHeight, float3 hitPoint)
        {
            float3 chest = _projectileLaunchPoint.AtChestOf(feet, bodyHeight);
            float3 aimPoint = hitPoint;

            for (int iteration = 0; iteration < LAUNCH_ITERATIONS; iteration++)
            {
                float3 forward = math.normalizesafe(aimPoint - chest, math.forward());
                float3 launch = _projectileLaunchPoint.Of(world, projectile, feet, bodyHeight, forward);
                aimPoint = TangentPointOf(launch, hitPoint, projectile);
            }

            return aimPoint;
        }

        public float FlightSecondsTo(float3 launch, float3 hitPoint, ProjectileDefinition projectile)
        {
            LiftedAim aim = LiftedAimOf(launch, hitPoint, projectile);

            return aim.FlightSeconds;
        }

        private float3 TangentPointOf(float3 launch, float3 hitPoint, ProjectileDefinition projectile)
        {
            LiftedAim aim = LiftedAimOf(launch, hitPoint, projectile);

            return aim.Point;
        }

        private LiftedAim LiftedAimOf(float3 launch, float3 hitPoint, ProjectileDefinition projectile)
        {
            float speed = math.max(projectile.Speed, MIN_DISTANCE);
            float horizontal = math.distance(launch.xz, hitPoint.xz);
            float seconds = math.distance(launch, hitPoint) / speed;
            float3 aimPoint = hitPoint;

            for (int iteration = 0; iteration < LIFT_ITERATIONS; iteration++)
            {
                float fall = -_projectileFall.VerticalShiftAfter(projectile, speed, seconds);
                float lift = math.min(math.max(fall, 0f), horizontal * MAX_LIFT_SHARE);
                aimPoint = hitPoint + math.up() * lift;
                seconds = SecondsAlong(launch, aimPoint, horizontal, speed);
            }

            return new LiftedAim(aimPoint, seconds);
        }

        private float SecondsAlong(float3 launch, float3 aimPoint, float horizontal, float speed)
        {
            float3 direction = math.normalizesafe(aimPoint - launch);
            float horizontalSpeed = speed * math.length(direction.xz);
            bool hasHorizontalFlight = horizontal > MIN_DISTANCE && horizontalSpeed > MIN_DISTANCE;

            return hasHorizontalFlight ? horizontal / horizontalSpeed : math.distance(launch, aimPoint) / speed;
        }

        private readonly struct LiftedAim
        {
            public readonly float3 Point;
            public readonly float FlightSeconds;

            public LiftedAim(float3 point, float flightSeconds)
            {
                Point = point;
                FlightSeconds = flightSeconds;
            }
        }
    }
}

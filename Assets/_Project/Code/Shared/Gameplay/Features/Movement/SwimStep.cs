using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class SwimStep
    {
        private const float SURFACE_TOLERANCE = 0.01f;
        private readonly HeightSeeker _heightSeeker;

        public SwimStep(HeightSeeker heightSeekerDependency)
        {
            _heightSeeker = heightSeekerDependency;
        }

        public bool IsSwimming(SwimSettings settings, float waterDepth, float bodyHeight)
        {
            return settings != null && waterDepth > bodyHeight * settings.SwimDepthShare;
        }

        public bool IsAtSurface(SwimSettings settings, float waterDepth, float bodyHeight)
        {
            return waterDepth <= FloatDepthOf(settings, bodyHeight) + SURFACE_TOLERANCE;
        }

        public float VerticalSpeedOf(
            float verticalSpeed,
            float waterDepth,
            float bodyHeight,
            bool wantsRise,
            bool wantsDive,
            SwimSettings settings
        )
        {
            bool isRising = wantsRise && wantsDive == false && IsAtSurface(settings, waterDepth, bodyHeight) == false;
            bool isDiving = wantsDive && wantsRise == false;

            if (isRising)
                return settings.RiseSpeed;

            if (isDiving)
                return -settings.DiveSpeed;

            float slowedSpeed = math.clamp(verticalSpeed, -settings.DiveSpeed, settings.RiseSpeed);
            float distanceUp = waterDepth - FloatDepthOf(settings, bodyHeight);

            return _heightSeeker.SpeedToward(distanceUp, slowedSpeed, settings.RiseSpeed, settings.BuoyancyAcceleration);
        }

        private float FloatDepthOf(SwimSettings settings, float bodyHeight)
        {
            return bodyHeight * settings.FloatDepthShare;
        }
    }
}

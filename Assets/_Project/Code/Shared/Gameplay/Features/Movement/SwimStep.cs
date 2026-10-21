using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public static class SwimStep
    {
        private const float SURFACE_TOLERANCE = 0.01f;

        public static bool IsSwimming(SwimSettings settings, float waterDepth, float bodyHeight)
        {
            return settings != null && waterDepth > bodyHeight * settings.SwimDepthShare;
        }

        public static bool IsAtSurface(SwimSettings settings, float waterDepth, float bodyHeight)
        {
            return waterDepth <= FloatDepthOf(settings, bodyHeight) + SURFACE_TOLERANCE;
        }

        public static float VerticalSpeedOf(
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

            return HeightSeeker.SpeedToward(distanceUp, slowedSpeed, settings.RiseSpeed, settings.BuoyancyAcceleration);
        }

        private static float FloatDepthOf(SwimSettings settings, float bodyHeight)
        {
            return bodyHeight * settings.FloatDepthShare;
        }
    }
}

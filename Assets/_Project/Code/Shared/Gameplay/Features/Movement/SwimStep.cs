using _Project.Code.Shared.EntitasCore;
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
            bool sinksWithoutRise,
            SwimSettings settings
        )
        {
            bool isRising = wantsRise && IsAtSurface(settings, waterDepth, bodyHeight) == false;
            bool isSinking = sinksWithoutRise && wantsRise == false;

            if (isRising)
                return settings.RiseSpeed;

            if (isSinking)
                return SinkingSpeedOf(verticalSpeed, settings);

            float slowedSpeed = math.clamp(verticalSpeed, -settings.SinkSpeed, settings.RiseSpeed);
            float distanceUp = waterDepth - FloatDepthOf(settings, bodyHeight);

            return _heightSeeker.SpeedToward(distanceUp, slowedSpeed, settings.RiseSpeed, settings.BuoyancyAcceleration);
        }

        // Falling into water stops at the sink speed at once, so momentum cannot carry the body to the bottom.
        private float SinkingSpeedOf(float verticalSpeed, SwimSettings settings)
        {
            float speedChange = settings.BuoyancyAcceleration * SimulationTime.TICK_DELTA;

            return math.max(verticalSpeed - speedChange, -settings.SinkSpeed);
        }

        private float FloatDepthOf(SwimSettings settings, float bodyHeight)
        {
            return bodyHeight * settings.FloatDepthShare;
        }
    }
}

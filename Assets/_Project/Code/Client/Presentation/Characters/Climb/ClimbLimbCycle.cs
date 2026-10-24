using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public static class ClimbLimbCycle
    {
        private const float HALF = 0.5f;
        private const float HALF_CYCLES_PER_CYCLE = 2f;

        // Normalize by the peak of smoothstep(s) - s to preserve the requested surge height.
        private const float SURGE_PEAK = 0.0962f;

        public static float HeightOffset(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            float share = CycleShare(pathMeters, phaseShift, stride);
            float plantedTravel = stride * plantShare;

            if (share < plantShare)
                return plantedTravel * (HALF - share / plantShare);

            float reach = (share - plantShare) / (1f - plantShare);

            return plantedTravel * (math.smoothstep(0f, 1f, reach) - HALF);
        }

        public static bool IsPlanted(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            return CycleShare(pathMeters, phaseShift, stride) < plantShare;
        }

        public static float SwingShare(float pathMeters, float phaseShift, float stride, float plantShare)
        {
            float share = CycleShare(pathMeters, phaseShift, stride);

            return math.saturate((share - plantShare) / (1f - plantShare));
        }

        public static float SurgeOffset(float pathMeters, float stride, float plantShare, float surgeHeight)
        {
            float halfCycle = HALF_CYCLES_PER_CYCLE * (pathMeters / stride - plantShare);
            float share = halfCycle - math.floor(halfCycle);
            float lead = math.smoothstep(0f, 1f, share) - share;

            return surgeHeight * lead / SURGE_PEAK;
        }

        private static float CycleShare(float pathMeters, float phaseShift, float stride)
        {
            float phase = pathMeters / stride + phaseShift;

            return phase - math.floor(phase);
        }
    }
}

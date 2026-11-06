using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    internal sealed class LeadingLegFinder
    {
        private const int LEFT = 0;

        private const int RIGHT = 1;

        private const int LEGS_PER_PAIR = 2;

        private const float BODY_CENTER = 0f;

        private readonly FootPlacementMemory _memory;

        public LeadingLegFinder(FootPlacementMemory memory)
        {
            _memory = memory;
        }

        // Moving sideways, the foot on that side opens the step; otherwise the first leg of the cycle does.
        public int LeadingLegOf(float3 velocity, quaternion rotation)
        {
            float3 local = math.mul(math.inverse(rotation), new float3(velocity.x, 0f, velocity.z));
            bool isMostlySideways = math.abs(local.x) > math.abs(local.z);
            int side = LEFT;

            if (isMostlySideways)
                side = local.x >= BODY_CENTER ? RIGHT : LEFT;

            int leading = side;

            for (int leg = side + LEGS_PER_PAIR; leg < _memory.LegCount; leg += LEGS_PER_PAIR)
            {
                if (IsEarlierInCycle(leg, leading))
                    leading = leg;
            }

            return leading;
        }

        public bool IsEarlierInCycle(int leg, int other)
        {
            float phase = _memory.PhaseOf(leg);
            float otherPhase = _memory.PhaseOf(other);

            return phase < otherPhase || (phase == otherPhase && leg < other);
        }
    }
}

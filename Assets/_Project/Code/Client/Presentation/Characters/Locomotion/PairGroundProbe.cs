using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class PairGroundProbe
    {
        private const float SEGMENT_PROBE_STEP = 0.25f;
        private const float SUPPORT_SEARCH_STEP = 0.125f;

        private const int MIN_SEGMENT_STEPS = 1;
        private const int FORWARD = 1;
        private const int BACKWARD = -1;
        private const int DIRECTION_STEP = 2;
        private const int LEFT_EDGE = -1;
        private const int RIGHT_EDGE = 1;
        private const float NO_PROBE_UP = 0f;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootReach _footReach;

        public PairGroundProbe(FootGroundQuery footGroundQueryDependency, FootReach footReachDependency)
        {
            _footGroundQuery = footGroundQueryDependency;
            _footReach = footReachDependency;
        }

        public float SegmentGroundOf(
            float3 root,
            quaternion rotation,
            in LegPairLayout layout,
            IWorld world,
            CharacterAnimationSettings settings,
            float fallback
        )
        {
            float highest = float.MinValue;
            float length = layout.GroundTo - layout.GroundFrom;
            int steps = math.max((int)math.ceil(length / SEGMENT_PROBE_STEP), MIN_SEGMENT_STEPS);

            for (int step = 0; step <= steps; step++)
            {
                float along = layout.GroundFrom + length * step / steps;

                for (int side = LEFT_EDGE; side <= RIGHT_EDGE; side++)
                {
                    float3 point = root + math.mul(rotation, new float3(side * layout.GroundHalfWidth, 0f, along));

                    if (_footGroundQuery.TryFindStandableGround(world, point, settings.Legs.GirdleProbeUp, settings.Legs.GroundProbeDown, out float ground))
                        highest = math.max(highest, ground);
                }
            }

            return highest == float.MinValue ? fallback : highest;
        }

        public bool TryFindSupportShift(
            float3 root,
            quaternion rotation,
            in LegPairLayout layout,
            float level,
            IWorld world,
            CharacterAnimationSettings settings,
            out float shift
        )
        {
            float reach = _footReach.MaxStepReachOf(layout.Body) * settings.Legs.StepReachUseShare;

            for (float distance = SUPPORT_SEARCH_STEP; distance <= reach; distance += SUPPORT_SEARCH_STEP)
            {
                for (int direction = FORWARD; direction >= BACKWARD; direction -= DIRECTION_STEP)
                {
                    float edge = direction * distance;

                    if (IsSupportAt(root, rotation, layout.ForwardOffset + edge, level, world, settings) == false)
                        continue;

                    float inner = edge + direction * SUPPORT_SEARCH_STEP;
                    bool isInnerSupported = math.abs(inner) <= reach
                        && IsSupportAt(root, rotation, layout.ForwardOffset + inner, level, world, settings);

                    shift = isInnerSupported ? inner : edge;

                    return true;
                }
            }

            shift = 0f;

            return false;
        }

        public float GroundBelow(IWorld world, float3 point, float probeDown, float fallback)
        {
            return _footGroundQuery.TryFindGround(world, point, NO_PROBE_UP, probeDown, out float ground) ? ground : fallback;
        }

        private bool IsSupportAt(float3 root, quaternion rotation, float along, float level, IWorld world, CharacterAnimationSettings settings)
        {
            float3 point = root + math.mul(rotation, new float3(0f, 0f, along));
            point.y = level;

            float hopHeight = settings.Legs.GirdleHopHeight;

            return _footGroundQuery.TryFindGround(world, point, hopHeight, hopHeight, out float ground)
                && math.abs(ground - level) <= hopHeight;
        }
    }
}

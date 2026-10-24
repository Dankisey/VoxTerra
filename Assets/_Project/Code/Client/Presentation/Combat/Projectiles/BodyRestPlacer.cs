using _Project.Code.Shared.Combat.Hitboxes;
using Unity.Mathematics;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{

    public sealed class BodyRestPlacer
    {
        private const float HALF = 0.5f;
        private const float MIN_LENGTH = 0.0001f;
        private const int AXIS_COUNT = 3;
        private const int SPOT_X = 0;
        private const int SPOT_Y = 1;
        private const int SPOT_Z = 2;
        private const int DEPTH = 3;
        private const int ROLL = 4;

        private readonly float3 _ahead = new float3(0f, 0f, 1f);
        private readonly SeededFraction _seededFraction;

        public BodyRestPlacer(SeededFraction seededFractionDependency)
        {
            _seededFraction = seededFractionDependency;
        }

        public BodyRestPlacement Place(
            BodyBox box,
            float3 incomingDirection,
            uint sourceNetworkId,
            uint predictionKey,
            BodyRestLook look
        )
        {
            float3 middle = box.Center;
            float3 half = math.max(box.Size * HALF, MIN_LENGTH);
            float3 flight = math.normalizesafe(incomingDirection, _ahead);

            float3 spot = middle + SpotShares(flight, sourceNetworkId, predictionKey, look) * half;
            float3 outward = math.normalizesafe(spot - middle, -flight);
            float3 direction = math.normalizesafe(math.lerp(flight, -outward, look.OutwardShare), flight);

            float3 entry = spot - direction * DistanceToFace(spot - middle, -direction, half);
            float depthShare = _seededFraction.Of(sourceNetworkId, (int)predictionKey, DEPTH);
            float depth = math.lerp(look.MinDepth, look.MaxDepth, depthShare);
            float3 inset = math.max(half - look.TipInset, 0f);
            float3 tip = math.clamp(entry + direction * depth, middle - inset, middle + inset);
            float roll = _seededFraction.Of(sourceNetworkId, (int)predictionKey, ROLL) * look.MaxRollDegrees;

            return new BodyRestPlacement(tip, direction, roll, entry, depth);
        }

        private float3 SpotShares(float3 flight, uint sourceNetworkId, uint predictionKey, BodyRestLook look)
        {
            float3 shares = new float3(
                Signed(_seededFraction.Of(sourceNetworkId, (int)predictionKey, SPOT_X)),
                Signed(_seededFraction.Of(sourceNetworkId, (int)predictionKey, SPOT_Y)),
                Signed(_seededFraction.Of(sourceNetworkId, (int)predictionKey, SPOT_Z))
            ) * look.SpotShare;

            int mainAxis = MainAxisOf(flight);
            float towardShooter = -math.sign(flight[mainAxis]);
            shares[mainAxis] = towardShooter * math.abs(shares[mainAxis]);

            return shares;
        }

        private float Signed(float fraction)
        {
            return fraction * 2f - 1f;
        }

        private int MainAxisOf(float3 direction)
        {
            float3 size = math.abs(direction);

            if (size.x >= size.y && size.x >= size.z)
                return 0;

            return size.y >= size.z ? 1 : 2;
        }

        private float DistanceToFace(float3 fromMiddle, float3 direction, float3 half)
        {
            float distance = float.MaxValue;

            for (int axis = 0; axis < AXIS_COUNT; axis++)
            {
                float step = direction[axis];

                if (math.abs(step) < MIN_LENGTH)
                    continue;

                float face = math.sign(step) * half[axis];
                distance = math.min(distance, (face - fromMiddle[axis]) / step);
            }

            return math.max(0f, distance);
        }
    }
}

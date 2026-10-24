using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Projectile
{
    public sealed class ClaimedAimPoint
    {
        public const float MAX_PROBE_DISTANCE = 64f;

        private const float ON_RAY_TOLERANCE = 0.05f;

        private const float MIN_DISTANCE = 0.0001f;
        private readonly CombatAimRayCast _combatAimRayCast;

        public ClaimedAimPoint(CombatAimRayCast combatAimRayCastDependency)
        {
            _combatAimRayCast = combatAimRayCastDependency;
        }

        public float3 Resolve(IWorld world, CombatAimRay ray, float maxDistance, float3 claimedPoint)
        {
            float rayLength = math.max(MIN_DISTANCE, maxDistance);
            bool isClaimAccepted = TryMeasureAlongRay(ray, claimedPoint, out float claimedDistance);

            if (isClaimAccepted == false)
                return FirstBlockAlong(world, ray, rayLength);

            float distance = math.min(claimedDistance, rayLength);

            return ray.Origin + ray.Direction * distance;
        }

        private bool TryMeasureAlongRay(CombatAimRay ray, float3 claimedPoint, out float distance)
        {
            distance = 0f;

            bool hasClaim = math.lengthsq(claimedPoint) > MIN_DISTANCE;

            if (hasClaim == false)
                return false;

            float3 offset = claimedPoint - ray.Origin;
            distance = math.dot(offset, ray.Direction);

            float3 offRay = offset - ray.Direction * distance;
            bool isAhead = distance > MIN_DISTANCE;
            bool isOnRay = math.lengthsq(offRay) <= ON_RAY_TOLERANCE * ON_RAY_TOLERANCE;

            return isAhead && isOnRay;
        }

        private float3 FirstBlockAlong(IWorld world, CombatAimRay ray, float rayLength)
        {
            float distance = _combatAimRayCast.DistanceToFirstBlock(world, ray, rayLength);

            return ray.Origin + ray.Direction * distance;
        }
    }
}

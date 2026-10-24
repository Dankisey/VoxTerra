using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Aiming
{
    public sealed class CombatAimRayCast
    {
        private const float MIN_DIRECTION = 0.0001f;
        private const int AXIS_COUNT = 3;
        private readonly VoxelRaycast _voxelRaycast;

        public CombatAimRayCast(VoxelRaycast voxelRaycastDependency)
        {
            _voxelRaycast = voxelRaycastDependency;
        }

        public float DistanceToFirstBlock(IWorld world, CombatAimRay ray, float maxDistance)
        {
            bool hasHitBlock = _voxelRaycast.TryFirstSolid(world, ray.Origin, ray.Direction, maxDistance, out float blockDistance);

            return hasHitBlock ? blockDistance : maxDistance;
        }

        public bool TryHitCharacterBox(
            CombatAimRay ray,
            float3 feet,
            float radius,
            float height,
            float maxDistance,
            out float distance
        )
        {
            float3 minimum = new float3(feet.x - radius, feet.y, feet.z - radius);
            float3 maximum = new float3(feet.x + radius, feet.y + height, feet.z + radius);

            return TryHitBox(ray, minimum, maximum, maxDistance, out distance);
        }

        public bool TryCrossYawBox(CombatAimRay ray, CombatHitShape box, float maxDistance, out float entry, out float exit)
        {
            quaternion toBox = quaternion.RotateY(-box.Yaw);
            float3 origin = math.mul(toBox, ray.Origin - box.Position);
            float3 direction = math.mul(toBox, ray.Direction);
            CombatAimRay localRay = new CombatAimRay(origin, direction);

            return TryCrossBox(localRay, -box.HalfSize, box.HalfSize, maxDistance, out entry, out exit);
        }

        public bool TryHitBox(CombatAimRay ray, float3 minimum, float3 maximum, float maxDistance, out float distance)
        {
            return TryCrossBox(ray, minimum, maximum, maxDistance, out distance, out _);
        }

        private bool TryCrossBox(
            CombatAimRay ray,
            float3 minimum,
            float3 maximum,
            float maxDistance,
            out float entry,
            out float exit
        )
        {
            entry = 0f;
            exit = 0f;

            float near = 0f;
            float far = maxDistance;

            for (int axis = 0; axis < AXIS_COUNT; axis++)
            {
                float direction = ray.Direction[axis];
                float origin = ray.Origin[axis];
                bool isParallelToSlab = math.abs(direction) < MIN_DIRECTION;

                if (isParallelToSlab)
                {
                    bool isOutsideSlab = origin < minimum[axis] || origin > maximum[axis];

                    if (isOutsideSlab)
                        return false;

                    continue;
                }

                float inverse = 1f / direction;
                float slabEntry = (minimum[axis] - origin) * inverse;
                float slabExit = (maximum[axis] - origin) * inverse;

                if (slabEntry > slabExit)
                    (slabEntry, slabExit) = (slabExit, slabEntry);

                near = math.max(near, slabEntry);
                far = math.min(far, slabExit);

                if (near > far)
                    return false;
            }

            entry = near;
            exit = far;

            return true;
        }
    }
}

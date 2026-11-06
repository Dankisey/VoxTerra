using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootReach
    {
        private readonly float3 _ahead = new float3(0f, 0f, 1f);

        public float MaxStepReachOf(in CharacterProportions body)
        {
            float3 home = new float3(body.StanceHalfWidth, 0f, 0f);

            return MaxStepReachOf(body, home, _ahead);
        }

        public float MaxStepReachOf(in CharacterProportions body, float3 homeOffset, float3 direction)
        {
            float drop = body.LegDrop;
            float horizontal = math.sqrt(math.max(body.LegReach * body.LegReach - drop * drop, 0f));

            float3 flatHome = new float3(homeOffset.x, 0f, homeOffset.z);
            float3 flatDirection = new float3(direction.x, 0f, direction.z);
            float length = math.length(flatDirection);

            if (length <= math.EPSILON)
                return 0f;

            flatDirection /= length;

            float along = math.dot(flatHome, flatDirection);
            float slack = horizontal * horizontal - math.lengthsq(flatHome);

            return math.max(-along + math.sqrt(math.max(along * along + slack, 0f)), 0f);
        }

        public float UsableStepReachOf(float maxReach, CharacterAnimationSettings settings)
        {
            return maxReach * settings.Legs.StepReachUseShare;
        }

        public float3 ClampedToJoint(float3 point, float3 joint, float maxDistance)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= maxDistance || distance <= math.EPSILON)
                return point;

            return joint + offset / distance * maxDistance;
        }

        public float3 BelowJoint(float3 point, float jointHeight, float clearance)
        {
            point.y = math.min(point.y, jointHeight - clearance);

            return point;
        }

        public float3 WithinJointReach(float3 point, float3 joint, float reach)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= reach || distance <= math.EPSILON)
                return point;

            return joint + offset * (reach / distance);
        }

        // Constrain horizontal reach proportionally; separate axis clamps move planted feet.
        public float3 ConstrainedToJoint(
            float3 point,
            float3 joint,
            quaternion rotation,
            float reach,
            float clearance,
            float lateralFloor
        )
        {
            float safeFloor = math.min(lateralFloor, reach);
            float maxDrop = math.sqrt(math.max(reach * reach - safeFloor * safeFloor, 0f));
            float safeClearance = math.min(clearance, maxDrop);

            point.y = math.clamp(point.y, joint.y - maxDrop, joint.y - safeClearance);

            float drop = joint.y - point.y;
            float horizontal = math.sqrt(math.max(reach * reach - drop * drop, 0f));
            float3 local = math.mul(math.inverse(rotation), point - joint);
            float2 flat = new float2(local.x, local.z);
            float length = math.length(flat);

            if (length > horizontal && length > math.EPSILON)
                flat *= horizontal / length;

            return joint + math.mul(rotation, new float3(flat.x, local.y, flat.y));
        }
    }
}

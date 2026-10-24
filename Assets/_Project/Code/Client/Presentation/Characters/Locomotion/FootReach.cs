using _Project.Code.Client.Presentation.Characters.Rig;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public static class FootReach
    {
        private static readonly float3 _ahead = new float3(0f, 0f, 1f);

        public static float MaxStepReachOf(in CharacterProportions body)
        {
            float3 home = new float3(body.StanceHalfWidth, 0f, 0f);

            return MaxStepReachOf(body, home, _ahead);
        }

        public static float MaxStepReachOf(in CharacterProportions body, float3 homeOffset, float3 direction)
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

        public static float UsableStepReachOf(float maxReach, CharacterAnimationSettings settings)
        {
            return maxReach * settings.Legs.StepReachUseShare;
        }

        public static float StepReachOf(
            float3 home,
            float3 velocity,
            float3 root,
            quaternion rotation,
            in CharacterProportions body
        )
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);

            if (math.length(horizontal) <= math.EPSILON)
                return MaxStepReachOf(body);

            quaternion inverse = math.inverse(rotation);

            return MaxStepReachOf(body, math.mul(inverse, home - root), math.mul(inverse, horizontal));
        }

        public static float3 ClampedBesideOther(
            float3 target,
            float3 otherFoot,
            float3 root,
            quaternion rotation,
            float sideSign,
            in CharacterProportions body
        )
        {
            quaternion inverse = math.inverse(rotation);
            float3 local = math.mul(inverse, target - root);
            float otherSide = math.mul(inverse, otherFoot - root).x * sideSign;
            float nearest = otherSide + body.MinFootSeparation;
            float side = math.clamp(local.x * sideSign, math.min(nearest, body.MaxFootSideways), body.MaxFootSideways);

            local.x = side * sideSign;

            return root + math.mul(rotation, local);
        }

        public static float3 ClampedToReach(float3 target, float3 home, float maxReach)
        {
            float3 offset = new float3(target.x - home.x, 0f, target.z - home.z);
            float distance = math.length(offset);

            if (distance <= maxReach || distance <= math.EPSILON)
                return target;

            offset = offset / distance * maxReach;

            return new float3(home.x + offset.x, target.y, home.z + offset.z);
        }

        public static float3 ClampedToJoint(float3 point, float3 joint, float maxDistance)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= maxDistance || distance <= math.EPSILON)
                return point;

            return joint + offset / distance * maxDistance;
        }

        public static float3 BelowJoint(float3 point, float jointHeight, float clearance)
        {
            point.y = math.min(point.y, jointHeight - clearance);

            return point;
        }

        public static float3 WithinJointReach(float3 point, float3 joint, float reach)
        {
            float3 offset = point - joint;
            float distance = math.length(offset);

            if (distance <= reach || distance <= math.EPSILON)
                return point;

            return joint + offset * (reach / distance);
        }

        // Constrain horizontal reach proportionally; separate axis clamps move planted feet.
        public static float3 ConstrainedToJoint(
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

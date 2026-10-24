using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootStepper
    {
        private const float HALF = 0.5f;
        private const float LEADING_FOOT_BACK = -1f;
        private const float TRAILING_FOOT_FORWARD = 1f;
        private const float POSITIVE_SIDE = 1f;
        private const float NEGATIVE_SIDE = -1f;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootReach _footReach;

        public FootStepper(FootGroundQuery footGroundQueryDependency, FootReach footReachDependency)
        {
            _footGroundQuery = footGroundQueryDependency;
            _footReach = footReachDependency;
        }

        public float3 StepTargetOf(
            IWorld world,
            float3 home,
            float3 velocity,
            float3 root,
            quaternion rotation,
            float3 otherFoot,
            float sideSign,
            bool isGrounded,
            in CharacterProportions body,
            float swingSeconds,
            float halfStep,
            in StepLayout layout,
            CharacterAnimationSettings settings
        )
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float speed = math.length(horizontal);
            float reach = _footReach.StepReachOf(home, velocity, root, rotation, body);
            float3 lead = horizontal * (swingSeconds * settings.Legs.StepLeadShare);

            if (speed > math.EPSILON)
                lead += horizontal / speed * halfStep;

            float3 target = home + lead;
            float3 futureHome = home + horizontal * swingSeconds;
            float3 futureRoot = root + horizontal * swingSeconds;

            if (layout.IsCappedDiagonal)
                target = CappedDiagonalTargetOf(horizontal, speed, futureRoot, rotation, sideSign, body);

            target = _footReach.ClampedToReach(target, futureHome, reach);

            if (layout.IsSideways)
                target = SidewaysTargetOf(target, horizontal, futureRoot, rotation, sideSign, layout.IsAtReachLimit, body);
            else if (layout.IsCappedDiagonal == false)
                target = _footReach.ClampedBesideOther(target, otherFoot, futureRoot, rotation, sideSign, body);

            target.y = _footGroundQuery.SupportedGroundOf(world, root, target, isGrounded, settings) + body.AnkleHeight;

            return _footGroundQuery.PushedOutOfSolids(world, target, home);
        }

        public bool IsSidewaysMovement(float3 velocity, quaternion rotation)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 local = math.mul(math.inverse(rotation), horizontal);

            return math.abs(local.x) > math.abs(local.z);
        }

        public bool IsDiagonalMovement(float3 velocity, quaternion rotation)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 local = math.abs(math.mul(math.inverse(rotation), horizontal));

            return local.x > math.EPSILON && local.z > math.EPSILON;
        }

        // Keep the separation axis pointing left even on backward diagonals.
        private float3 CappedDiagonalTargetOf(
            float3 horizontal,
            float speed,
            float3 futureRoot,
            quaternion rotation,
            float sideSign,
            in CharacterProportions body
        )
        {
            float3 direction = horizontal / speed;
            float3 separationAxis = math.cross(direction, math.up());
            float3 bodyRight = math.mul(rotation, math.right());

            if (math.dot(separationAxis, bodyRight) > 0f)
                separationAxis = -separationAxis;

            float halfSeparation = body.MinFootSeparation * HALF;
            float horizontalReach = math.sqrt(math.max(body.LegReach * body.LegReach - body.LegDrop * body.LegDrop, 0f));
            float forwardReach = math.sqrt(math.max(horizontalReach * horizontalReach - halfSeparation * halfSeparation, 0f));

            return futureRoot
                + direction * forwardReach
                - separationAxis * (sideSign * halfSeparation);
        }

        private float3 SidewaysTargetOf(
            float3 target,
            float3 horizontal,
            float3 futureRoot,
            quaternion rotation,
            float sideSign,
            bool isAtReachLimit,
            in CharacterProportions body
        )
        {
            quaternion inverse = math.inverse(rotation);
            float3 localVelocity = math.mul(inverse, horizontal);
            float3 localTarget = math.mul(inverse, target - futureRoot);
            float movementSide = localVelocity.x >= 0f ? POSITIVE_SIDE : NEGATIVE_SIDE;
            bool isLeadingFoot = sideSign == movementSide;
            float trailingSide = isAtReachLimit ? body.MaxFootSideways : 0f;
            float lengthwiseSign = isLeadingFoot ? LEADING_FOOT_BACK : TRAILING_FOOT_FORWARD;

            localTarget.x = movementSide * (isLeadingFoot ? body.MaxFootSideways : trailingSide);
            localTarget.z += lengthwiseSign * body.StanceHalfWidth;

            return futureRoot + math.mul(rotation, localTarget);
        }
    }
}

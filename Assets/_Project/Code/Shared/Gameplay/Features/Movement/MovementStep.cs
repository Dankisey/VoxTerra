using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public static class MovementStep
    {
        private const int AXIS_X = 0;
        private const int AXIS_Y = 1;
        private const int AXIS_Z = 2;
        private const int MIN_SUBSTEPS = 1;

        public static MovementState Execute(
            MovementState state,
            InputCommand input,
            MovementBody body,
            IWorld world,
            MovementSettings settings
        )
        {
            PlayerSimulationState playerState = new() { Movement = state };
            PlayerCombatContent combatContent = new PlayerCombatContent(DodgeDefinition.Default);

            return PlayerSimulationStep.Execute(playerState, input, body, world, settings, combatContent).Movement;
        }

        public static float3 WorldDirectionOf(float2 moveAxis, float yaw)
        {
            return math.mul(quaternion.RotateY(yaw), ClampToUnitLength(moveAxis));
        }

        public static float3 WithHorizontalSpeed(float3 velocity, float3 direction, float speed)
        {
            float3 horizontal = direction * speed;

            return new float3(horizontal.x, velocity.y, horizontal.z);
        }

        public static float3 ImpulseKeptAfterTick(float3 impulse, bool isGrounded, MovementSettings settings)
        {
            float3 horizontal = new(impulse.x, 0f, impulse.z);

            return isGrounded ? horizontal * settings.KnockbackKeptPerTick : horizontal;
        }

        public static float3 WithJumpSpeed(float3 velocity, float jumpSpeed)
        {
            return new float3(velocity.x, jumpSpeed, velocity.z);
        }

        public static float3 Fall(float3 velocity, MovementSettings settings)
        {
            float acceleratedSpeed = velocity.y + settings.Gravity * SimulationTime.TICK_DELTA;
            float fallSpeed = math.max(acceleratedSpeed, settings.MaxFallSpeed);

            return new float3(velocity.x, fallSpeed, velocity.z);
        }

        public static void MoveThroughVoxels(
            IWorld world,
            MovementSettings settings,
            float halfWidth,
            float height,
            ref float3 position,
            ref float3 velocity
        )
        {
            int substeps = SubstepCountOf(velocity, settings);

            for (int substep = 0; substep < substeps; substep++)
            {
                float3 stepDelta = velocity * (SimulationTime.TICK_DELTA / substeps);

                MoveAlongAxis(world, AXIS_Y, stepDelta.y, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(world, AXIS_X, stepDelta.x, halfWidth, height, ref position, ref velocity);
                MoveAlongAxis(world, AXIS_Z, stepDelta.z, halfWidth, height, ref position, ref velocity);
            }
        }

        public static bool HasMoveDirection(float3 direction)
        {
            return math.lengthsq(direction) >= MovementConstants.MIN_DIRECTION_LENGTH_SQUARED;
        }

        public static quaternion TurnedTowards(quaternion rotation, float3 direction, MovementSettings settings)
        {
            quaternion target = quaternion.LookRotationSafe(direction, math.up());
            float step = math.saturate(settings.TurnToMovementRate * SimulationTime.TICK_DELTA);

            return math.slerp(rotation, target, step);
        }

        // Keep yaw unwrapped so fast mouse turns do not reverse direction.
        public static float TurnedTowardsLook(float bodyYaw, float lookYaw, bool isMoving, MovementSettings settings)
        {
            if (isMoving)
                return lookYaw;

            float difference = lookYaw - bodyYaw;
            float distance = math.abs(difference);
            float deadZone = math.radians(settings.StandingTurnDeadZoneDegrees);

            if (distance <= deadZone)
                return bodyYaw;

            float limit = math.radians(settings.StandingMaxTurnDegreesPerTick);
            bool isFarBehind = distance > math.PI;

            if (isFarBehind)
                limit = math.max(limit, distance * settings.StandingTurnCatchUpShare);

            return bodyYaw + math.clamp(difference, -limit, limit);
        }

        public static quaternion TurnedAtMost(quaternion from, quaternion to, float maxRadians)
        {
            float fromYaw = YawOf(from);
            float difference = YawOf(to) - fromYaw;
            float shortestDifference = math.atan2(math.sin(difference), math.cos(difference));
            float step = math.clamp(shortestDifference, -maxRadians, maxRadians);

            return quaternion.RotateY(fromYaw + step);
        }

        public static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        private static float3 ClampToUnitLength(float2 moveAxis)
        {
            float3 direction = new(moveAxis.x, 0f, moveAxis.y);
            float lengthSquared = math.lengthsq(direction);

            if (lengthSquared <= 1f)
                return direction;

            return direction / math.sqrt(lengthSquared);
        }

        private static int SubstepCountOf(float3 velocity, MovementSettings settings)
        {
            float distance = math.length(velocity) * SimulationTime.TICK_DELTA;
            int substepsByDistance = (int)math.ceil(distance / settings.MaxSubstepDistance);

            return math.max(MIN_SUBSTEPS, substepsByDistance);
        }

        private static void MoveAlongAxis(
            IWorld world,
            int axis,
            float amount,
            float halfWidth,
            float height,
            ref float3 position,
            ref float3 velocity
        )
        {
            if (amount == 0f)
                return;

            float before = position[axis];
            position[axis] += amount;

            if (VoxelBox.IsBlocked(world, position, halfWidth, height, out int3 blockMin, out int3 blockMax) == false)
                return;

            float wanted = position[axis];
            float resolved = ResolvedCoordinateOf(axis, amount, halfWidth, height, blockMin, blockMax);
            // An occupied start must not make collision correction reverse this substep.
            position[axis] = math.clamp(resolved, math.min(before, wanted), math.max(before, wanted));
            velocity[axis] = 0f;
        }

        private static float ResolvedCoordinateOf(int axis, float amount, float halfWidth, float height, int3 blockMin, int3 blockMax)
        {
            bool isMovingForward = amount > 0f;

            if (axis == AXIS_Y)
                return isMovingForward ? blockMax.y - height : blockMin.y + 1;

            return isMovingForward ? blockMax[axis] - halfWidth : blockMin[axis] + 1 + halfWidth;
        }
    }
}

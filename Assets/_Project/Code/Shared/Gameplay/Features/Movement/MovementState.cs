using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public struct MovementState
    {
        public float3 Position;

        public float3 Velocity;

        public float3 Direction;

        public quaternion Rotation;

        public float Yaw;

        public bool IsGrounded;

        public bool IsSwimming;

        public float3 StepUpDirection;

        public bool IsJumpRequested;

        public float3 PendingImpulse;

        public bool IsSteppingUp => math.lengthsq(StepUpDirection) > 0f;
    }
}

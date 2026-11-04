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

        public bool IsRunning;

        public bool IsJumpRequested;

        public float3 PendingImpulse;
    }
}

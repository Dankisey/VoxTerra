using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Prediction
{
    public readonly struct PlayerSnapshotMovement
    {
        public MovementState WithoutDerivedFields(MovementState movement)
        {
            movement.Direction = float3.zero;
            movement.Rotation = quaternion.RotateY(movement.Yaw);
            movement.IsJumpRequested = false;
            return movement;
        }
    }
}

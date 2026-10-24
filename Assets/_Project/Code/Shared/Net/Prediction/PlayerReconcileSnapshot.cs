using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Prediction
{
    public struct PlayerReconcileSnapshot : IReconcileData
    {
        public uint Tick;

        public PlayerSimulationState State;

        public PlayerReconcileSnapshot(uint tick, PlayerSimulationState state)
        {
            Tick = tick;
            State = state;
            State.Movement = WithoutDerivedFields(state.Movement);
        }

        /// <remarks>
        /// The snapshot carries only fields the step cannot derive, so a local snapshot
        /// and one read from the wire restore the same state.
        /// </remarks>
        public static MovementState WithoutDerivedFields(MovementState movement)
        {
            movement.Direction = float3.zero;
            movement.Rotation = quaternion.RotateY(movement.Yaw);
            movement.IsJumpRequested = false;

            return movement;
        }

        public uint GetTick()
        {
            return Tick;
        }

        public void SetTick(uint value)
        {
            Tick = value;
        }

        public void Dispose()
        {
        }
    }
}

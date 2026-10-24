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
            State.Movement = default(PlayerSnapshotMovement).WithoutDerivedFields(state.Movement);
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

using FishNet.Object.Prediction;
using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Input
{
    public struct InputCommand : IReplicateData
    {
        public uint Tick;

        public float2 MoveAxis;

        public float Yaw;

        public float Pitch;

        public bool IsJumpHeld;

        public PlayerInputButtons HeldButtons;

        public PlayerInputButtons PressedButtons;

        public byte CombatZoom;

        public ushort RequestId;

        public uint ClaimedTick;

        public float3 CameraPosition;

        public float3 AimPoint;

        public uint AimTargetNetworkId;

        public InputCommand(uint tick, float2 moveAxis, float yaw, float pitch, bool isJumpRequested)
            : this(
                tick,
                moveAxis,
                yaw,
                pitch,
                isJumpRequested,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                0,
                tick
            )
        {
        }

        public InputCommand(
            uint tick,
            float2 moveAxis,
            float yaw,
            float pitch,
            bool isJumpHeld,
            PlayerInputButtons heldButtons,
            PlayerInputButtons pressedButtons,
            byte combatZoom,
            ushort requestId,
            uint claimedTick = 0u,
            float3 cameraPosition = default(float3),
            float3 aimPoint = default(float3),
            uint aimTargetNetworkId = 0u
        )
        {
            Tick = tick;
            MoveAxis = moveAxis;
            Yaw = yaw;
            Pitch = pitch;
            IsJumpHeld = isJumpHeld;
            HeldButtons = heldButtons;
            PressedButtons = pressedButtons;
            CombatZoom = combatZoom;
            RequestId = requestId;
            ClaimedTick = claimedTick == 0u ? tick : claimedTick;
            CameraPosition = cameraPosition;
            AimPoint = aimPoint;
            AimTargetNetworkId = aimTargetNetworkId;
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

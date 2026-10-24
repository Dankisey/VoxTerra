using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Input
{
    public struct LastKnownInput
    {
        private float _yaw;
        private float _pitch;
        private float3 _cameraPosition;
        private float3 _aimPoint;
        private uint _aimTargetNetworkId;
        private long _claimedTickOffset;

        public void Remember(InputCommand command)
        {
            _yaw = command.Yaw;
            _pitch = command.Pitch;
            _cameraPosition = command.CameraPosition;
            _aimPoint = command.AimPoint;
            _aimTargetNetworkId = command.AimTargetNetworkId;
            _claimedTickOffset = (long)command.ClaimedTick - command.Tick;
        }

        public InputCommand Filled(InputCommand missing)
        {
            return new InputCommand(
                missing.Tick,
                missing.MoveAxis,
                _yaw,
                _pitch,
                missing.IsJumpHeld,
                missing.HeldButtons,
                missing.PressedButtons,
                missing.CombatZoom,
                missing.RequestId,
                ClaimedTickOf(missing.Tick),
                _cameraPosition,
                _aimPoint,
                _aimTargetNetworkId
            );
        }

        private uint ClaimedTickOf(uint tick)
        {
            long claimed = tick + _claimedTickOffset;
            bool isClaimedTickKnown = claimed > 0L;

            return isClaimedTickKnown ? (uint)claimed : tick;
        }
    }
}

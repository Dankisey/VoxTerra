using Unity.Mathematics;

namespace _Project.Code.Shared.Net.Input
{
    public struct LastKnownInput
    {
        private float2 _moveAxis;
        private float _yaw;
        private float _pitch;
        private bool _isJumpHeld;
        private PlayerInputButtons _heldButtons;
        private byte _combatZoom;
        private ushort _requestId;
        private float3 _cameraPosition;
        private float3 _aimPoint;
        private uint _aimTargetNetworkId;

        public void Remember(InputCommand command)
        {
            _moveAxis = command.MoveAxis;
            _yaw = command.Yaw;
            _pitch = command.Pitch;
            _isJumpHeld = command.IsJumpHeld;
            _heldButtons = command.HeldButtons;
            _combatZoom = command.CombatZoom;
            _requestId = command.RequestId;
            _cameraPosition = command.CameraPosition;
            _aimPoint = command.AimPoint;
            _aimTargetNetworkId = command.AimTargetNetworkId;
        }

        public readonly InputCommand Filled(InputCommand missing)
        {
            return new InputCommand(
                missing.Tick,
                _moveAxis,
                _yaw,
                _pitch,
                _isJumpHeld,
                _heldButtons,
                PlayerInputButtons.None,
                _combatZoom,
                _requestId,
                missing.ClaimedTick,
                _cameraPosition,
                _aimPoint,
                _aimTargetNetworkId
            );
        }
    }
}

using _Project.Code.Shared.Net;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Camera;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Нажатия копятся по кадрам до ближайшего тика, а оси читаются в момент тика:
    /// у осей важно только последнее значение.
    /// </remarks>
    public sealed class DesktopInputSource : IInputSource, ITickable
    {
        private readonly PressedInputBuffer _pressedButtons = new();
        private readonly CombatCameraInputState _combatCamera;
        private readonly CombatContentState _combatContent;
        private readonly CameraSettings _cameraSettings;
        private readonly MouseLook _look;

        private ushort _nextRequestId;

        public DesktopInputSource(
            CombatCameraInputState combatCamera,
            CombatContentState combatContent,
            CameraSettings cameraSettings,
            MouseLook look
        )
        {
            _combatCamera = combatCamera;
            _combatContent = combatContent;
            _cameraSettings = cameraSettings;
            _look = look;
        }

        public void Tick()
        {
            float time = Time.unscaledTime;

            // До чтения новых: пока своего персонажа нет, накопленное не забирает никто.
            _pressedButtons.DropStale(time);

            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
                _pressedButtons.Add(DesktopKeyBindings.ReadPressedButtons(keyboard), time);

            Mouse mouse = Mouse.current;
            bool isCursorCaptured = Cursor.lockState == CursorLockMode.Locked;
            bool isAttackClicked = mouse != null && isCursorCaptured && mouse.leftButton.wasPressedThisFrame;

            if (isAttackClicked)
                _pressedButtons.Add(PlayerInputButtons.PrimaryAttack, time);
        }

        public InputCommand ReadCommand(uint tick)
        {
            bool isCombatZoomAvailable = _combatCamera.IsCombatMode && _combatContent.IsValidated;

            if (isCombatZoomAvailable)
            {
                float zoomDelta = _look.ConsumeZoomDelta();
                _combatCamera.ApplyZoomDelta(zoomDelta, _combatContent.Aim, _cameraSettings.CombatZoomStep);
            }

            PlayerInputButtons pressedButtons = _pressedButtons.Consume();
            bool hasNewRequest = pressedButtons != PlayerInputButtons.None;

            if (hasNewRequest)
                _nextRequestId++;

            Keyboard keyboard = Keyboard.current;
            float2 moveAxis = DesktopKeyBindings.ReadMoveAxis(keyboard);
            bool isJumpHeld = DesktopKeyBindings.IsJumpHeld(keyboard);
            PlayerInputButtons heldButtons = DesktopKeyBindings.ReadHeldButtons(keyboard, Mouse.current);

            return new InputCommand(
                tick,
                moveAxis,
                _look.Yaw,
                _look.Pitch,
                isJumpHeld,
                heldButtons,
                pressedButtons,
                _combatCamera.Zoom,
                _nextRequestId,
                cameraPosition: _combatCamera.Position
            );
        }
    }
}

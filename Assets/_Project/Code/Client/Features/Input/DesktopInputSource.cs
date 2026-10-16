using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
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
        private readonly CombatRequestCounter _requests = new();
        private readonly CombatCameraInputState _combatCamera;
        private readonly CombatContentState _combatContent;
        private readonly CameraSettings _cameraSettings;
        private readonly MouseLook _look;
        private readonly CrosshairProbe _crosshair;

        public DesktopInputSource(
            CombatCameraInputState combatCamera,
            CombatContentState combatContent,
            CameraSettings cameraSettings,
            MouseLook look,
            IWorld world,
            CombatantViews combatants,
            Contexts contexts
        )
        {
            _combatCamera = combatCamera;
            _combatContent = combatContent;
            _cameraSettings = cameraSettings;
            _look = look;
            _crosshair = new CrosshairProbe(world, combatants, contexts.game);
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

            Keyboard keyboard = Keyboard.current;
            float2 moveAxis = DesktopKeyBindings.ReadMoveAxis(keyboard);
            bool isJumpHeld = DesktopKeyBindings.IsJumpHeld(keyboard);
            PlayerInputButtons pressedButtons = _pressedButtons.Consume();
            PlayerInputButtons heldButtons = DesktopKeyBindings.ReadHeldButtons(keyboard, Mouse.current);
            ushort requestId = _requests.Advance(pressedButtons, heldButtons);
            float yaw = _look.Yaw;
            float pitch = _look.Pitch;
            float3 cameraPosition = _combatCamera.Position;
            CrosshairAim aim = _crosshair.Probe(cameraPosition, yaw, pitch);

            return new InputCommand(
                tick,
                moveAxis,
                yaw,
                pitch,
                isJumpHeld,
                heldButtons,
                pressedButtons,
                _combatCamera.Zoom,
                requestId,
                cameraPosition: cameraPosition,
                aimPoint: aim.Point,
                aimTargetNetworkId: aim.TargetNetworkId
            );
        }
    }
}

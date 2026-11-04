using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Features.Input
{
    public sealed class DesktopInputSource : IInputSource, ITickable
    {
        private readonly PressedInputBuffer _pressedButtons = new();
        private readonly CombatRequestCounter _requests = new();
        private readonly RunLatch _runLatch = new();
        private readonly MovementSettings _movementSettings;
        private readonly CombatCameraInputState _combatCamera;
        private readonly CombatContentState _combatContent;
        private readonly CameraSettings _cameraSettings;
        private readonly MouseLook _look;
        private readonly CrosshairProbe _crosshair;
        private readonly BodyHitboxFinder _bodyHitboxFinder;
        private readonly DesktopKeyBindings _desktopKeyBindings;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly LookDirection _lookDirection;
        private readonly CombatAimRayCast _combatAimRayCast;
        private readonly CursorLock _cursor;

        public DesktopInputSource(
            CombatCameraInputState combatCamera,
            CombatContentState combatContent,
            CameraSettings cameraSettings,
            MouseLook look,
            IWorld world,
            CombatantViews combatants,
            Contexts contexts,
            BodyHitboxFinder bodyHitboxFinderDependency,
            DesktopKeyBindings desktopKeyBindingsDependency,
            LivingEntityFinder livingEntityFinderDependency,
            LookDirection lookDirectionDependency,
            CombatAimRayCast combatAimRayCastDependency,
            CursorLock cursor,
            MovementSettings movementSettings
        )
        {
            _cursor = cursor;
            _movementSettings = movementSettings;
            _combatAimRayCast = combatAimRayCastDependency;
            _bodyHitboxFinder = bodyHitboxFinderDependency;
            _desktopKeyBindings = desktopKeyBindingsDependency;
            _livingEntityFinder = livingEntityFinderDependency;
            _lookDirection = lookDirectionDependency;
            _combatCamera = combatCamera;
            _combatContent = combatContent;
            _cameraSettings = cameraSettings;
            _look = look;
            _crosshair = new CrosshairProbe(world, combatants, contexts.game,
                bodyHitboxFinderDependency: _bodyHitboxFinder,
                livingEntityFinderDependency: _livingEntityFinder,
                lookDirectionDependency: _lookDirection,
                combatAimRayCastDependency: _combatAimRayCast
            );
        }

        public void Tick()
        {
            float time = Time.unscaledTime;

            _pressedButtons.DropStale(time);

            Keyboard keyboard = GameplayKeyboard();

            if (keyboard != null)
                _pressedButtons.Add(_desktopKeyBindings.ReadPressedButtons(keyboard), time);

            Mouse mouse = GameplayMouse();
            bool isAttackClicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            _runLatch.Update(_desktopKeyBindings.ReadRunKeys(keyboard, mouse), time, _movementSettings.RunDoubleTapSeconds);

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

            Keyboard keyboard = GameplayKeyboard();
            float2 moveAxis = _desktopKeyBindings.ReadMoveAxis(keyboard);
            bool isJumpHeld = _desktopKeyBindings.IsJumpHeld(keyboard);
            PlayerInputButtons pressedButtons = _pressedButtons.Consume();
            PlayerInputButtons heldButtons = _desktopKeyBindings.ReadHeldButtons(keyboard, GameplayMouse());

            if (_runLatch.IsOn)
                heldButtons |= PlayerInputButtons.Run;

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

        // A free cursor means a menu or another window has the input.
        private Keyboard GameplayKeyboard()
        {
            return _cursor.IsCaptured ? Keyboard.current : null;
        }

        private Mouse GameplayMouse()
        {
            return _cursor.IsCaptured ? Mouse.current : null;
        }
    }
}

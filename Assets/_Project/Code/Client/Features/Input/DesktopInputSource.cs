using _Project.Code.Shared.Net;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Camera;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Читает клавиатуру и мышь и собирает из них намерение игрока.
    /// </summary>
    /// <remarks>
    /// Однократные события — нажатия боевых кнопок, щелчки колеса — накапливаются в кадре
    /// и держатся до ближайшего тика. Без накопления события, случившиеся между
    /// тиками, теряются: при 30 Гц это происходит постоянно и на ощупь выглядит
    /// как «игра не реагирует». Ждут они при этом не вечно, а свой срок годности —
    /// см. <see cref="PressedInputBuffer"/>: до спавна собственного персонажа забирать
    /// накопленное просто некому.
    ///
    /// Непрерывные оси, наоборот, читаются прямо в момент тика: их последнее значение
    /// и есть актуальное, запоминать историю кадров незачем.
    ///
    /// Взгляд накапливается только при захваченном курсоре. Иначе после выхода в меню
    /// движение мыши по интерфейсу продолжало бы вращать камеру.
    ///
    /// Старый UnityEngine.Input в проекте не используется — он выгружен и упадёт в рантайме.
    /// </remarks>
    public sealed class DesktopInputSource : IInputSource, ICameraLook, ITickable
    {
        private const float LOOK_SENSITIVITY_DEGREES_PER_PIXEL = 0.12f;
        private const float MIN_PITCH_DEGREES = -75f;
        private const float MAX_PITCH_DEGREES = 80f;

        /// <summary>Одна «ступенька» колеса в Input System равна 120 единицам.</summary>
        private const float WHEEL_NOTCH = 120f;

        private float _yaw;
        private float _pitch;
        private float _zoomDelta;
        private ushort _nextRequestId;
        private readonly PressedInputBuffer _pressedButtons = new PressedInputBuffer();
        private readonly CombatCameraInputState _combatCamera;
        private readonly CombatContentState _combatContent;
        private readonly CameraSettings _cameraSettings;

        public DesktopInputSource(
            CombatCameraInputState combatCamera,
            CombatContentState combatContent,
            CameraSettings cameraSettings)
        {
            _combatCamera = combatCamera;
            _combatContent = combatContent;
            _cameraSettings = cameraSettings;
        }

        public float Yaw => _yaw;

        public float Pitch => _pitch;

        public void Tick()
        {
            float time = Time.unscaledTime;

            // Протухшие нажатия выбрасываются до чтения новых: пока своего персонажа нет,
            // накопленное не забирает никто, и без этого щелчок по окну доживал до спавна.
            _pressedButtons.DropStale(time);

            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
                _pressedButtons.Add(ReadPressedKeyboardButtons(keyboard), time);

            Mouse mouse = Mouse.current;

            if (mouse == null)
                return;

            _zoomDelta += mouse.scroll.ReadValue().y / WHEEL_NOTCH;

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            if (mouse.leftButton.wasPressedThisFrame)
                _pressedButtons.Add(PlayerInputButtons.PrimaryAttack, time);

            Vector2 lookDelta = mouse.delta.ReadValue() * LOOK_SENSITIVITY_DEGREES_PER_PIXEL;
            _yaw += math.radians(lookDelta.x);
            _pitch = math.clamp(
                _pitch - math.radians(lookDelta.y),
                math.radians(MIN_PITCH_DEGREES),
                math.radians(MAX_PITCH_DEGREES));
        }

        public InputCommand ReadCommand(uint tick)
        {
            if (_combatCamera.IsCombatMode && _combatContent.IsValidated)
            {
                _combatCamera.ApplyZoomDelta(
                    _zoomDelta,
                    _combatContent.Aim,
                    _cameraSettings.CombatZoomStep);
                _zoomDelta = 0f;
            }

            PlayerInputButtons pressedButtons = _pressedButtons.Consume();

            if (pressedButtons != PlayerInputButtons.None)
                _nextRequestId++;

            return new InputCommand(
                tick,
                ReadMoveAxis(),
                _yaw,
                _pitch,
                IsJumpHeld(),
                ReadHeldButtons(),
                pressedButtons,
                _combatCamera.Zoom,
                _nextRequestId,
                0u,
                _combatCamera.Position);
        }

        public float ConsumeZoomDelta()
        {
            float zoomDelta = _zoomDelta;
            _zoomDelta = 0f;

            return zoomDelta;
        }

        private static float2 ReadMoveAxis()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return float2.zero;

            float2 axis = float2.zero;

            if (keyboard.wKey.isPressed)
                axis.y += 1f;

            if (keyboard.sKey.isPressed)
                axis.y -= 1f;

            if (keyboard.dKey.isPressed)
                axis.x += 1f;

            if (keyboard.aKey.isPressed)
                axis.x -= 1f;

            float lengthSquared = math.lengthsq(axis);

            if (lengthSquared <= 1f)
                return axis;

            return axis / math.sqrt(lengthSquared);
        }

        private static bool IsJumpHeld()
        {
            Keyboard keyboard = Keyboard.current;

            return keyboard != null && keyboard.spaceKey.isPressed;
        }

        /// <summary>Зажатый Alt или Ctrl отдаёт клавиши способностей отладочному перебору слотов.</summary>
        /// <remarks>
        /// Иначе каждая смена способности в слоте тратила бы заряд той, что в нём стояла:
        /// перебор висит на тех же Q, E и R, и без этой проверки нажатие уходило бы обоим.
        /// </remarks>
        private static bool IsSlotSwapHeld(Keyboard keyboard)
        {
            return keyboard.leftAltKey.isPressed
                || keyboard.rightAltKey.isPressed
                || keyboard.leftCtrlKey.isPressed
                || keyboard.rightCtrlKey.isPressed;
        }

        private static PlayerInputButtons ReadHeldButtons()
        {
            PlayerInputButtons buttons = PlayerInputButtons.None;
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && IsSlotSwapHeld(keyboard) == false)
            {
                if (keyboard.leftShiftKey.isPressed)
                    buttons |= PlayerInputButtons.Dodge;

                if (keyboard.qKey.isPressed)
                    buttons |= PlayerInputButtons.AbilityOne;

                if (keyboard.eKey.isPressed)
                    buttons |= PlayerInputButtons.AbilityTwo;

                if (keyboard.rKey.isPressed)
                    buttons |= PlayerInputButtons.AbilityThree;
            }

            Mouse mouse = Mouse.current;

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked && mouse.leftButton.isPressed)
                buttons |= PlayerInputButtons.PrimaryAttack;

            return buttons;
        }

        private static PlayerInputButtons ReadPressedKeyboardButtons(Keyboard keyboard)
        {
            PlayerInputButtons buttons = PlayerInputButtons.None;

            if (keyboard.leftShiftKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.Dodge;

            if (IsSlotSwapHeld(keyboard))
                return buttons;

            if (keyboard.qKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.AbilityOne;

            if (keyboard.eKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.AbilityTwo;

            if (keyboard.rKey.wasPressedThisFrame)
                buttons |= PlayerInputButtons.AbilityThree;

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame)
                buttons |= PlayerInputButtons.SwitchWeapon;

            return buttons;
        }
    }
}

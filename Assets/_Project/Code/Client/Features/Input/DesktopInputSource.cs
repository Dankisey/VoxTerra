using _Project.Code.Shared.Net;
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
    /// Однократные события — нажатие прыжка, щелчки колеса — накапливаются в кадре
    /// и держатся до ближайшего потребителя. Без накопления события, случившиеся между
    /// тиками, теряются: при 30 Гц это происходит постоянно и на ощупь выглядит
    /// как «игра не реагирует».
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
        private bool _isJumpLatched;

        public float Yaw => _yaw;

        public float Pitch => _pitch;

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                _isJumpLatched = true;

            Mouse mouse = Mouse.current;

            if (mouse == null)
                return;

            _zoomDelta += mouse.scroll.ReadValue().y / WHEEL_NOTCH;

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 lookDelta = mouse.delta.ReadValue() * LOOK_SENSITIVITY_DEGREES_PER_PIXEL;
            _yaw += math.radians(lookDelta.x);
            _pitch = math.clamp(
                _pitch - math.radians(lookDelta.y),
                math.radians(MIN_PITCH_DEGREES),
                math.radians(MAX_PITCH_DEGREES));
        }

        public InputCommand ReadCommand(uint tick)
        {
            bool isJumpRequested = _isJumpLatched;
            _isJumpLatched = false;

            return new InputCommand(tick, ReadMoveAxis(), _yaw, _pitch, isJumpRequested);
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
    }
}

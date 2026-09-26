using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Взгляд копится только при захваченном курсоре, иначе мышь над меню вращала бы камеру.
    /// </remarks>
    public sealed class MouseLook : ICameraLook, ITickable
    {
        private const float LOOK_SENSITIVITY_DEGREES_PER_PIXEL = 0.12f;
        private const float MIN_PITCH_DEGREES = -75f;
        private const float MAX_PITCH_DEGREES = 80f;

        /// <summary>Одна «ступенька» колеса в Input System равна 120 единицам.</summary>
        private const float WHEEL_NOTCH = 120f;

        private float _zoomDelta;

        public float Yaw { get; private set; }
        public float Pitch { get; private set; }

        public void Tick()
        {
            Mouse mouse = Mouse.current;

            if (mouse == null)
                return;

            _zoomDelta += mouse.scroll.ReadValue().y / WHEEL_NOTCH;

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 lookDelta = mouse.delta.ReadValue() * LOOK_SENSITIVITY_DEGREES_PER_PIXEL;
            float unclampedPitch = Pitch - math.radians(lookDelta.y);

            Yaw += math.radians(lookDelta.x);
            Pitch = math.clamp(unclampedPitch, math.radians(MIN_PITCH_DEGREES), math.radians(MAX_PITCH_DEGREES));
        }

        public float ConsumeZoomDelta()
        {
            float zoomDelta = _zoomDelta;
            _zoomDelta = 0f;

            return zoomDelta;
        }
    }
}

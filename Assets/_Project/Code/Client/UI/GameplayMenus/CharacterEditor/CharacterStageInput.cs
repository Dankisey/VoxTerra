using System;
using UnityEngine.UIElements;

namespace _Project.Code.Client.UI.GameplayMenus.CharacterEditor
{
    public sealed class CharacterStageInput : IDisposable
    {
        private const float WHEEL_NOTCH = 3f;
        private const int LEFT_BUTTON = 0;

        private readonly VisualElement _area;
        private readonly Action<float> _turn;
        private readonly Action<float> _zoom;
        private bool _isDragging;

        public CharacterStageInput(VisualElement area, Action<float> turn, Action<float> zoom)
        {
            _area = area;
            _turn = turn;
            _zoom = zoom;
            _area.RegisterCallback<PointerDownEvent>(OnPointerDown);
            _area.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            _area.RegisterCallback<PointerUpEvent>(OnPointerUp);
            _area.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            _area.RegisterCallback<WheelEvent>(OnWheel);
        }

        public void Dispose()
        {
            _area.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            _area.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            _area.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            _area.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            _area.UnregisterCallback<WheelEvent>(OnWheel);
        }

        private void OnPointerDown(PointerDownEvent pointerDown)
        {
            if (pointerDown.button != LEFT_BUTTON)
                return;

            _isDragging = true;
            _area.CapturePointer(pointerDown.pointerId);
        }

        private void OnPointerMove(PointerMoveEvent pointerMove)
        {
            if (_isDragging)
                _turn(pointerMove.deltaPosition.x);
        }

        private void OnPointerUp(PointerUpEvent pointerUp)
        {
            if (pointerUp.button != LEFT_BUTTON)
                return;

            _isDragging = false;
            _area.ReleasePointer(pointerUp.pointerId);
        }

        private void OnCaptureOut(PointerCaptureOutEvent captureOut)
        {
            _isDragging = false;
        }

        private void OnWheel(WheelEvent wheel)
        {
            _zoom(-wheel.delta.y / WHEEL_NOTCH);
            wheel.StopPropagation();
        }
    }
}

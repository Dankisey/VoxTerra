using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Отдельно от камеры, потому что захват курсора — состояние окна: в M9 его будет
    /// отпускать любое открытое окно интерфейса. Escape обрабатывается ради билда —
    /// в редакторе Unity отпускает курсор сама.
    /// </remarks>
    public sealed class CursorLock : IInitializable, ITickable, IDisposable
    {
        public void Initialize()
        {
            Capture();
        }

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            bool isEscapePressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;

            if (isEscapePressed)
            {
                Release();

                return;
            }

            Mouse mouse = Mouse.current;
            bool isCaptured = Cursor.lockState == CursorLockMode.Locked;

            if (mouse == null || isCaptured)
                return;

            if (mouse.leftButton.wasPressedThisFrame)
                Capture();
        }

        public void Dispose()
        {
            Release();
        }

        private static void Capture()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void Release()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Держит курсор захваченным, пока игрок находится в игре.
    /// </summary>
    /// <remarks>
    /// Отдельный класс, а не поле камеры: захват курсора — состояние окна, и в вехе M9
    /// его начнут отпускать не только по Escape, но и при любом открытом окне интерфейса.
    /// Держать это внутри камеры значило бы, что про курсор придётся помнить каждому,
    /// кто открывает окно.
    ///
    /// В редакторе Unity сама отпускает курсор по Escape, поэтому обработка Escape здесь —
    /// ради билда, а не ради редактора.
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

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Release();

                return;
            }

            Mouse mouse = Mouse.current;

            if (mouse == null || Cursor.lockState == CursorLockMode.Locked)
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

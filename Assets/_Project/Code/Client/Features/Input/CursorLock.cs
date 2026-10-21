using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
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

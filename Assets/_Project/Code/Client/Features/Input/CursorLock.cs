using System;
using _Project.Code.Client.UI.EscapeMenu;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    public sealed class CursorLock : IInitializable, ITickable, IDisposable
    {
        private readonly EscapeMenuState _escapeMenu;

        public CursorLock(EscapeMenuState escapeMenu)
        {
            _escapeMenu = escapeMenu;
        }

        public void Initialize()
        {
            Capture();
        }

        public void Tick()
        {
            bool isCaptured = Cursor.lockState == CursorLockMode.Locked;

            if (_escapeMenu.IsOpen)
            {
                if (isCaptured)
                    Release();

                return;
            }

            Mouse mouse = Mouse.current;

            if (mouse == null || isCaptured)
                return;

            if (mouse.leftButton.wasPressedThisFrame)
                Capture();
        }

        public void Dispose()
        {
            Release();
        }

        private void Capture()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Release()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}

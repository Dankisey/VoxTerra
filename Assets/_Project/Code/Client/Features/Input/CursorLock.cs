using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    // The only reader of Cursor.lockState: gameplay input acts only while the cursor is captured.
    public sealed class CursorLock : IInitializable, ITickable, IDisposable
    {
        private readonly MenuScreenStack _screens;

        private bool _wasMenuOpen;

        public CursorLock(MenuScreenStack screens)
        {
            _screens = screens;
        }

        public bool IsCaptured => Cursor.lockState == CursorLockMode.Locked;

        public void Initialize()
        {
            if (_screens.IsEmpty)
                Capture();
        }

        // Closing the last menu returns control at once; after the window lost focus a click captures again.
        public void Tick()
        {
            bool isMenuOpen = _screens.IsEmpty == false;
            bool hasMenuClosed = _wasMenuOpen && isMenuOpen == false;
            _wasMenuOpen = isMenuOpen;

            if (isMenuOpen)
            {
                if (IsCaptured)
                    Release();

                return;
            }

            if (IsCaptured)
                return;

            Mouse mouse = Mouse.current;
            bool isClicked = mouse != null && mouse.leftButton.wasPressedThisFrame;

            if (hasMenuClosed || isClicked)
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

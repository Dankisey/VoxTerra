using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using Zenject;

namespace _Project.Code.Client.UI.Screens
{
    // Only the top screen is visible and owns focus; Back acts on it.
    public sealed class MenuScreenStack : ITickable
    {
        public event Action BackPressedWithoutScreen;

        private readonly List<MenuScreen> _screens = new();

        public bool IsEmpty => _screens.Count == 0;

        private MenuScreen Top => _screens[_screens.Count - 1];

        public void Tick()
        {
            Keyboard keyboard = Keyboard.current;
            bool isBackPressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;

            if (isBackPressed)
                Back();
        }

        public void Open(MenuScreen screen)
        {
            if (IsEmpty == false)
                Top.Hide();

            _screens.Remove(screen);
            _screens.Add(screen);
            screen.Show();
        }

        public void Close(MenuScreen screen)
        {
            int index = _screens.IndexOf(screen);

            if (index < 0)
                return;

            bool wasTop = index == _screens.Count - 1;
            _screens.RemoveAt(index);
            screen.Hide();

            if (wasTop && IsEmpty == false)
                Top.Show();
        }

        public void Back()
        {
            if (IsEmpty)
                BackPressedWithoutScreen?.Invoke();
            else
                Top.GoBack();
        }
    }
}

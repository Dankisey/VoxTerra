using System;
using UnityEngine.UIElements;

namespace _Project.Code.Client.UI.Screens
{
    public sealed class MenuScreen
    {
        public const string HIDDEN_CLASS = "game-screen--hidden";

        private readonly VisualElement _root;
        private readonly Focusable _defaultFocus;

        private Action _back;

        public MenuScreen(VisualElement root, Focusable defaultFocus)
        {
            _root = root;
            _defaultFocus = defaultFocus;
            _root.AddToClassList(HIDDEN_CLASS);
            _root.RegisterCallback<PointerEnterEvent>(FocusHoveredButton, TrickleDown.TrickleDown);
        }

        public bool IsShown => _root.ClassListContains(HIDDEN_CLASS) == false;

        public MenuScreen WithBack(Action back)
        {
            _back = back;

            return this;
        }

        internal void Show()
        {
            _root.RemoveFromClassList(HIDDEN_CLASS);
            _root.schedule.Execute(FocusDefault);
        }

        internal void Hide()
        {
            _root.AddToClassList(HIDDEN_CLASS);
        }

        internal void GoBack()
        {
            _back?.Invoke();
        }

        // Hover moves focus, so the mouse and the keyboard never highlight two buttons at once.
        private void FocusHoveredButton(PointerEnterEvent pointerEnter)
        {
            if (pointerEnter.target is not Button button)
                return;

            if (button.enabledInHierarchy)
                button.Focus();
        }

        private void FocusDefault()
        {
            bool canFocus = IsShown && _defaultFocus != null;

            if (canFocus)
                _defaultFocus.Focus();
        }
    }
}

using System;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Screens
{
    // Cancel is the default focus, so a stray Enter never confirms.
    public sealed class ConfirmDialog : IInitializable
    {
        private const string SCREEN = "confirm-screen";
        private const string MESSAGE_LABEL = "confirm-message";
        private const string CANCEL_BUTTON = "confirm-cancel-button";
        private const string ACCEPT_BUTTON = "confirm-accept-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;

        private MenuScreen _screen;
        private Label _message;
        private Button _accept;
        private Action _confirmed;

        public ConfirmDialog(IMenuRoot root, MenuScreenStack screens)
        {
            _root = root;
            _screens = screens;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button cancel = root.Q<Button>(CANCEL_BUTTON);
            _message = root.Q<Label>(MESSAGE_LABEL);
            _accept = root.Q<Button>(ACCEPT_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), cancel).WithBack(Close);
            cancel.clicked += Close;
            _accept.clicked += OnAccepted;
        }

        public void Ask(string message, string acceptText, Action confirmed)
        {
            _message.text = message;
            _accept.text = acceptText;
            _confirmed = confirmed;
            _screens.Open(_screen);
        }

        private void Close()
        {
            _confirmed = null;
            _screens.Close(_screen);
        }

        private void OnAccepted()
        {
            Action confirmed = _confirmed;
            Close();
            confirmed?.Invoke();
        }
    }
}

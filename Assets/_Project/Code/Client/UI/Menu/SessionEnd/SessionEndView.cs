using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.SessionEnd
{
    public sealed class SessionEndView : IInitializable, IDisposable
    {
        private const string SCREEN = "session-end-screen";
        private const string REASON_LABEL = "session-end-reason";
        private const string BACK_BUTTON = "session-end-back-button";
        private const string RECONNECT_BUTTON = "session-end-reconnect-button";
        private const string BUTTON_ROW = "session-end-buttons";
        private const string CENTERED_ROW_CLASS = "game-screen__row--centered";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly SessionEndViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;
        private Label _reason;
        private Button _reconnect;
        private VisualElement _buttonRow;

        public SessionEndView(IMenuRoot root, MenuScreenStack screens, SessionEndViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button back = root.Q<Button>(BACK_BUTTON);
            _reason = root.Q<Label>(REASON_LABEL);
            _reconnect = root.Q<Button>(RECONNECT_BUTTON);
            _buttonRow = root.Q(BUTTON_ROW);
            _screen = new MenuScreen(root.Q(SCREEN), back).WithBack(Close);
            _binder.BindPending(_reconnect, _viewModel.IsReconnecting, "Joining...");
            back.clicked += Close;
            _reconnect.clicked += _viewModel.Reconnect;
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        public void OpenIfSessionEndedWithReason()
        {
            if (_viewModel.TryGetReason(out string reason) == false)
                return;

            bool isReconnectHidden = _viewModel.CanReconnect == false;
            _reason.text = reason;
            _reconnect.EnableInClassList(MenuScreen.HIDDEN_CLASS, isReconnectHidden);
            _buttonRow.EnableInClassList(CENTERED_ROW_CLASS, isReconnectHidden);
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }
    }
}

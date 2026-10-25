using System;
using _Project.Code.Client.UI.Screens;
using R3;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus.SessionLoading
{
    // The screen covers the empty scene until the own character exists.
    public sealed class SessionLoadingView : IInitializable, ITickable, IDisposable
    {
        private const string SCREEN = "loading-screen";
        private const string TEXT_LABEL = "loading-text";
        private const string CANCEL_BUTTON = "loading-cancel-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly SessionLoadingViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;

        public SessionLoadingView(IMenuRoot root, MenuScreenStack screens, SessionLoadingViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button cancel = root.Q<Button>(CANCEL_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), cancel).WithBack(_viewModel.CancelIfJoining);
            _viewModel.Refresh();
            _binder.BindText(root.Q<Label>(TEXT_LABEL), _viewModel.Text);
            _binder.BindShown(cancel, _viewModel.IsJoining);
            _binder.BindPending(cancel, _viewModel.IsCancelling, "Cancelling...");
            cancel.clicked += _viewModel.CancelIfJoining;
            _screens.Open(_screen);
            _binder.Subscribe(_viewModel.HasOwnCharacter.Where(hasCharacter => hasCharacter), _ => Close());
        }

        public void Tick()
        {
            if (_screen.IsShown)
                _viewModel.Refresh();
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        private void Close()
        {
            _screens.Close(_screen);
        }
    }
}

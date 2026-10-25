using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.DirectConnect
{
    public sealed class DirectConnectView : IInitializable, IDisposable
    {
        private const string SCREEN = "direct-screen";
        private const string ADDRESS_FIELD = "direct-address-field";
        private const string ERROR_LABEL = "direct-error";
        private const string CANCEL_BUTTON = "direct-cancel-button";
        private const string JOIN_BUTTON = "direct-join-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly DirectConnectViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;

        public DirectConnectView(IMenuRoot root, MenuScreenStack screens, DirectConnectViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            TextField address = root.Q<TextField>(ADDRESS_FIELD);
            Button join = root.Q<Button>(JOIN_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), address).WithBack(Close);
            _binder.BindField(address, _viewModel.Address);
            _binder.BindText(root.Q<Label>(ERROR_LABEL), _viewModel.Error);
            _binder.BindPending(join, _viewModel.IsJoining, "Joining...");
            root.Q<Button>(CANCEL_BUTTON).clicked += Close;
            join.clicked += OnJoinClicked;
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        public void Open()
        {
            _viewModel.Reset();
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnJoinClicked()
        {
            _viewModel.TryJoin();
        }
    }
}

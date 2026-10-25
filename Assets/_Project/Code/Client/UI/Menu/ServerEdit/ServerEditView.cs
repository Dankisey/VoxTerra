using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.ServerEdit
{
    public sealed class ServerEditView : IInitializable, IDisposable
    {
        private const string SCREEN = "server-edit-screen";
        private const string TITLE_LABEL = "server-edit-title";
        private const string NAME_FIELD = "server-name-field";
        private const string ADDRESS_FIELD = "server-address-field";
        private const string ERROR_LABEL = "server-edit-error";
        private const string CANCEL_BUTTON = "server-edit-cancel-button";
        private const string DONE_BUTTON = "server-edit-done-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ServerEditViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;

        public ServerEditView(IMenuRoot root, MenuScreenStack screens, ServerEditViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            TextField name = root.Q<TextField>(NAME_FIELD);
            _screen = new MenuScreen(root.Q(SCREEN), name).WithBack(Close);
            _binder.BindText(root.Q<Label>(TITLE_LABEL), _viewModel.Title);
            _binder.BindField(name, _viewModel.Name);
            _binder.BindField(root.Q<TextField>(ADDRESS_FIELD), _viewModel.Address);
            _binder.BindText(root.Q<Label>(ERROR_LABEL), _viewModel.Error);
            root.Q<Button>(CANCEL_BUTTON).clicked += Close;
            root.Q<Button>(DONE_BUTTON).clicked += OnDoneClicked;
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        public void OpenForNewServer()
        {
            _viewModel.BeginNewServer();
            _screens.Open(_screen);
        }

        public void OpenForEdit(int index)
        {
            _viewModel.BeginEdit(index);
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnDoneClicked()
        {
            if (_viewModel.TrySave())
                Close();
        }
    }
}

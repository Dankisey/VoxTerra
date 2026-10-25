using System;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.Nickname
{
    public sealed class NicknameView : IInitializable, IDisposable
    {
        private const string SCREEN = "nickname-screen";
        private const string NICKNAME_FIELD = "nickname-field";
        private const string HINT_LABEL = "nickname-hint";
        private const string ERROR_LABEL = "nickname-error";
        private const string CANCEL_BUTTON = "nickname-cancel-button";
        private const string DONE_BUTTON = "nickname-done-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly NicknameViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;

        public NicknameView(IMenuRoot root, MenuScreenStack screens, NicknameViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            TextField nickname = root.Q<TextField>(NICKNAME_FIELD);
            root.Q<Label>(HINT_LABEL).text = _viewModel.Hint;
            _screen = new MenuScreen(root.Q(SCREEN), nickname).WithBack(Close);
            _binder.BindField(nickname, _viewModel.Nickname);
            _binder.BindText(root.Q<Label>(ERROR_LABEL), _viewModel.Error);
            root.Q<Button>(CANCEL_BUTTON).clicked += Close;
            root.Q<Button>(DONE_BUTTON).clicked += OnDoneClicked;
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

        private void OnDoneClicked()
        {
            if (_viewModel.TrySave())
                Close();
        }
    }
}

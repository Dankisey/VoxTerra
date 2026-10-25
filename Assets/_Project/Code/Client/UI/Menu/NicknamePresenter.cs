using System;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Shared.Net.Session;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    public sealed class NicknamePresenter : IInitializable
    {
        private const string SCREEN = "nickname-screen";
        private const string NICKNAME_FIELD = "nickname-field";
        private const string HINT_LABEL = "nickname-hint";
        private const string ERROR_LABEL = "nickname-error";
        private const string CANCEL_BUTTON = "nickname-cancel-button";
        private const string DONE_BUTTON = "nickname-done-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly PlayerProfileStore _profile;

        private MenuScreen _screen;
        private TextField _nickname;
        private Label _error;
        private Action _changed;

        public NicknamePresenter(IMenuRoot root, MenuScreenStack screens, PlayerProfileStore profile)
        {
            _root = root;
            _screens = screens;
            _profile = profile;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _nickname = root.Q<TextField>(NICKNAME_FIELD);
            _error = root.Q<Label>(ERROR_LABEL);
            root.Q<Label>(HINT_LABEL).text = $"{NicknameRules.MIN_LENGTH} to {NicknameRules.MAX_LENGTH} letters, digits, or _.";
            _screen = new MenuScreen(root.Q(SCREEN), _nickname).WithBack(Close);
            root.Q<Button>(CANCEL_BUTTON).clicked += Close;
            root.Q<Button>(DONE_BUTTON).clicked += OnDoneClicked;
        }

        public void Open(Action changed)
        {
            _changed = changed;
            _nickname.value = _profile.Nickname;
            _error.text = string.Empty;
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnDoneClicked()
        {
            if (_profile.TryRename(_nickname.value.Trim()) == false)
            {
                _error.text = "This nickname is not allowed.";

                return;
            }

            Close();
            _changed?.Invoke();
        }
    }
}

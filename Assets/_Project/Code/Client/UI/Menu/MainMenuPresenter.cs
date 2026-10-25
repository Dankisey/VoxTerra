using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.UI.Screens;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    // Initializes after the other menu presenters, because it opens their screens.
    public sealed class MainMenuPresenter : IInitializable
    {
        private const string SCREEN = "main-screen";
        private const string PLAY_BUTTON = "play-button";
        private const string JOIN_BUTTON = "join-button";
        private const string PROFILE_BUTTON = "profile-button";
        private const string QUIT_BUTTON = "quit-button";
        private const string VERSION_LABEL = "version-label";
        private const string NICKNAME_LABEL = "nickname-label";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly PlayerProfileStore _profile;
        private readonly PlayScreenPresenter _play;
        private readonly ServerListPresenter _servers;
        private readonly NicknamePresenter _nickname;
        private readonly SessionEndPresenter _sessionEnd;

        private Label _nicknameLabel;

        public MainMenuPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            PlayerProfileStore profile,
            PlayScreenPresenter play,
            ServerListPresenter servers,
            NicknamePresenter nickname,
            SessionEndPresenter sessionEnd
        )
        {
            _root = root;
            _screens = screens;
            _profile = profile;
            _play = play;
            _servers = servers;
            _nickname = nickname;
            _sessionEnd = sessionEnd;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button play = root.Q<Button>(PLAY_BUTTON);
            _nicknameLabel = root.Q<Label>(NICKNAME_LABEL);
            root.Q<Label>(VERSION_LABEL).text = Application.version;
            play.clicked += _play.Open;
            root.Q<Button>(JOIN_BUTTON).clicked += _servers.Open;
            root.Q<Button>(PROFILE_BUTTON).clicked += OnProfileClicked;
            root.Q<Button>(QUIT_BUTTON).clicked += Application.Quit;
            ShowNickname();
            _screens.Open(new MenuScreen(root.Q(SCREEN), play));
            _sessionEnd.OpenIfSessionEndedWithReason();
        }

        private void OnProfileClicked()
        {
            _nickname.Open(ShowNickname);
        }

        private void ShowNickname()
        {
            _nicknameLabel.text = _profile.Nickname;
        }
    }
}

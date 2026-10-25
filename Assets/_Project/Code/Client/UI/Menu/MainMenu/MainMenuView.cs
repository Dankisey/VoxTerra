using System;
using _Project.Code.Client.UI.Menu.Nickname;
using _Project.Code.Client.UI.Menu.Play;
using _Project.Code.Client.UI.Menu.ServerList;
using _Project.Code.Client.UI.Menu.SessionEnd;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.MainMenu
{
    // Initializes after the other menu views, because it opens their screens.
    public sealed class MainMenuView : IInitializable, IDisposable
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
        private readonly MainMenuViewModel _viewModel;
        private readonly ElementBinder _binder;
        private readonly PlayView _play;
        private readonly ServerListView _servers;
        private readonly NicknameView _nickname;
        private readonly SessionEndView _sessionEnd;

        public MainMenuView(
            IMenuRoot root,
            MenuScreenStack screens,
            MainMenuViewModel viewModel,
            ElementBinder binder,
            PlayView play,
            ServerListView servers,
            NicknameView nickname,
            SessionEndView sessionEnd
        )
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
            _play = play;
            _servers = servers;
            _nickname = nickname;
            _sessionEnd = sessionEnd;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button play = root.Q<Button>(PLAY_BUTTON);
            root.Q<Label>(VERSION_LABEL).text = _viewModel.Version;
            _binder.BindText(root.Q<Label>(NICKNAME_LABEL), _viewModel.Nickname);
            play.clicked += _play.Open;
            root.Q<Button>(JOIN_BUTTON).clicked += _servers.Open;
            root.Q<Button>(PROFILE_BUTTON).clicked += _nickname.Open;
            root.Q<Button>(QUIT_BUTTON).clicked += _viewModel.Quit;
            _screens.Open(new MenuScreen(root.Q(SCREEN), play));
            _sessionEnd.OpenIfSessionEndedWithReason();
        }

        public void Dispose()
        {
            _binder.Dispose();
        }
    }
}

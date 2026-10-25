using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus
{
    // Gameplay loads before the connection starts, so the wait is shown here rather than in the menu.
    // The screen covers the empty scene until the own character exists.
    public sealed class SessionLoadingPresenter : IInitializable, ITickable
    {
        private const string SCREEN = "loading-screen";
        private const string TEXT_LABEL = "loading-text";
        private const string CANCEL_BUTTON = "loading-cancel-button";
        private const string LOADING_TEXT = "Loading the world...";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly ServerAddressParser _addressFormat;
        private readonly PendingButtonMarker _pending;
        private readonly LocalPlayerEntity _localPlayer;

        private MenuScreen _screen;
        private Label _text;
        private Button _cancel;

        public SessionLoadingPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            ISessionControl session,
            PlayerProfileStore profile,
            ServerAddressParser addressFormat,
            PendingButtonMarker pending,
            Contexts contexts
        )
        {
            _root = root;
            _screens = screens;
            _session = session;
            _profile = profile;
            _addressFormat = addressFormat;
            _pending = pending;
            _localPlayer = new LocalPlayerEntity(contexts.game);
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _text = root.Q<Label>(TEXT_LABEL);
            _cancel = root.Q<Button>(CANCEL_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), _cancel).WithBack(CancelIfJoining);
            _cancel.clicked += CancelIfJoining;
            ShowState();
            _screens.Open(_screen);
        }

        public void Tick()
        {
            if (_screen.IsShown == false)
                return;

            bool hasOwnCharacter = _localPlayer.Entity != null;

            if (hasOwnCharacter)
                _screens.Close(_screen);
            else
                ShowState();
        }

        private void ShowState()
        {
            bool isJoining = _session.IsJoining;
            _text.text = isJoining ? $"Connecting to {JoinAddress()}..." : LOADING_TEXT;
            _cancel.EnableInClassList(MenuScreen.HIDDEN_CLASS, isJoining == false);
        }

        private string JoinAddress()
        {
            return _addressFormat.Format(_profile.LastAddress, (ushort)_profile.LastPort);
        }

        private void CancelIfJoining()
        {
            if (_session.IsJoining == false)
                return;

            _pending.Mark(_cancel, "Cancelling...");
            _session.CancelJoin();
        }
    }
}

using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Shared.Net.Session;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    public sealed class SessionEndPresenter : IInitializable
    {
        private const string SCREEN = "session-end-screen";
        private const string REASON_LABEL = "session-end-reason";
        private const string BACK_BUTTON = "session-end-back-button";
        private const string RECONNECT_BUTTON = "session-end-reconnect-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly SessionEndText _texts;
        private readonly BuildVersionReader _buildVersions;
        private readonly PendingButtonMarker _pending;

        private MenuScreen _screen;
        private Label _reason;
        private Button _reconnect;

        public SessionEndPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            ISessionControl session,
            PlayerProfileStore profile,
            SessionEndText texts,
            BuildVersionReader buildVersions,
            PendingButtonMarker pending
        )
        {
            _root = root;
            _screens = screens;
            _session = session;
            _profile = profile;
            _texts = texts;
            _buildVersions = buildVersions;
            _pending = pending;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button back = root.Q<Button>(BACK_BUTTON);
            _reason = root.Q<Label>(REASON_LABEL);
            _reconnect = root.Q<Button>(RECONNECT_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), back).WithBack(Close);
            back.clicked += Close;
            _reconnect.clicked += OnReconnectClicked;
        }

        public void OpenIfSessionEndedWithReason()
        {
            string reason = _texts.Describe(_session.LastEnd, _buildVersions.Read());

            if (reason.Length == 0)
                return;

            bool canReconnect = _session.CanReconnect && string.IsNullOrEmpty(_profile.LastAddress) == false;
            _reason.text = reason;
            _reconnect.EnableInClassList(MenuScreen.HIDDEN_CLASS, canReconnect == false);
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnReconnectClicked()
        {
            _pending.Mark(_reconnect, "Joining...");
            _session.JoinAsync(_profile.LastAddress, (ushort)_profile.LastPort).Forget();
        }
    }
}

using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    public sealed class DirectConnectPresenter : IInitializable
    {
        private const string SCREEN = "direct-screen";
        private const string ADDRESS_FIELD = "direct-address-field";
        private const string ERROR_LABEL = "direct-error";
        private const string CANCEL_BUTTON = "direct-cancel-button";
        private const string JOIN_BUTTON = "direct-join-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly ServerAddressParser _addresses;
        private readonly PendingButtonMarker _pending;

        private MenuScreen _screen;
        private TextField _address;
        private Label _error;
        private Button _join;

        public DirectConnectPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            ISessionControl session,
            PlayerProfileStore profile,
            ServerAddressParser addresses,
            PendingButtonMarker pending
        )
        {
            _root = root;
            _screens = screens;
            _session = session;
            _profile = profile;
            _addresses = addresses;
            _pending = pending;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _address = root.Q<TextField>(ADDRESS_FIELD);
            _error = root.Q<Label>(ERROR_LABEL);
            _join = root.Q<Button>(JOIN_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), _address).WithBack(Close);
            root.Q<Button>(CANCEL_BUTTON).clicked += Close;
            _join.clicked += OnJoinClicked;
        }

        public void Open()
        {
            bool hasLastAddress = string.IsNullOrEmpty(_profile.LastAddress) == false;
            _address.value = hasLastAddress ? _addresses.Format(_profile.LastAddress, (ushort)_profile.LastPort) : string.Empty;
            _error.text = string.Empty;
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnJoinClicked()
        {
            if (_addresses.TryParse(_address.value, out string address, out ushort port) == false)
            {
                _error.text = ServerAddressParser.INVALID_ADDRESS_TEXT;

                return;
            }

            _pending.Mark(_join, "Joining...");
            _session.JoinAsync(address, port).Forget();
        }
    }
}

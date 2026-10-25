using System;
using System.Globalization;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Shared.Net.Launch;
using _Project.Code.Shared.Net.Session;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    public sealed class MainMenuPresenter : IInitializable, IDisposable
    {
        private const string NICKNAME_FIELD = "nickname-field";
        private const string SEED_FIELD = "seed-field";
        private const string HOST_PORT_FIELD = "host-port-field";
        private const string MAX_PLAYERS_FIELD = "max-players-field";
        private const string HOST_BUTTON = "host-button";
        private const string ADDRESS_FIELD = "address-field";
        private const string JOIN_PORT_FIELD = "join-port-field";
        private const string JOIN_BUTTON = "join-button";
        private const string RECONNECT_BUTTON = "reconnect-button";
        private const string QUIT_BUTTON = "quit-button";
        private const string STATUS_LABEL = "status-label";

        private readonly UIDocument _document;
        private readonly ISessionControl _session;
        private readonly PlayerProfileStore _profile;
        private readonly SessionEndText _endTexts;
        private readonly BuildVersionReader _buildVersions;

        private TextField _nickname;
        private TextField _seed;
        private TextField _hostPort;
        private TextField _maxPlayers;
        private TextField _address;
        private TextField _joinPort;
        private Button _host;
        private Button _join;
        private Button _reconnect;
        private Button _quit;
        private Label _status;

        public MainMenuPresenter(
            UIDocument document,
            ISessionControl session,
            PlayerProfileStore profile,
            SessionEndText endTexts,
            BuildVersionReader buildVersions
        )
        {
            _document = document;
            _session = session;
            _profile = profile;
            _endTexts = endTexts;
            _buildVersions = buildVersions;
        }

        public void Initialize()
        {
            FindElements();
            FillDefaults();
            _host.clicked += OnHostClicked;
            _join.clicked += OnJoinClicked;
            _reconnect.clicked += OnReconnectClicked;
            _quit.clicked += OnQuitClicked;
        }

        public void Dispose()
        {
            _host.clicked -= OnHostClicked;
            _join.clicked -= OnJoinClicked;
            _reconnect.clicked -= OnReconnectClicked;
            _quit.clicked -= OnQuitClicked;
        }

        private void FindElements()
        {
            VisualElement root = _document.rootVisualElement;
            _nickname = root.Q<TextField>(NICKNAME_FIELD);
            _seed = root.Q<TextField>(SEED_FIELD);
            _hostPort = root.Q<TextField>(HOST_PORT_FIELD);
            _maxPlayers = root.Q<TextField>(MAX_PLAYERS_FIELD);
            _address = root.Q<TextField>(ADDRESS_FIELD);
            _joinPort = root.Q<TextField>(JOIN_PORT_FIELD);
            _host = root.Q<Button>(HOST_BUTTON);
            _join = root.Q<Button>(JOIN_BUTTON);
            _reconnect = root.Q<Button>(RECONNECT_BUTTON);
            _quit = root.Q<Button>(QUIT_BUTTON);
            _status = root.Q<Label>(STATUS_LABEL);
        }

        private void FillDefaults()
        {
            string defaultPort = SessionLimits.DEFAULT_PORT.ToString(CultureInfo.InvariantCulture);
            _nickname.value = _profile.Nickname;
            _seed.value = string.Empty;
            _hostPort.value = defaultPort;
            _maxPlayers.value = SessionLimits.DEFAULT_MAX_PLAYERS.ToString(CultureInfo.InvariantCulture);
            _address.value = NetworkLaunchArguments.LOCAL_ADDRESS;
            _joinPort.value = defaultPort;
            _status.text = _endTexts.Describe(_session.LastEnd, _buildVersions.Read());
        }

        private void OnHostClicked()
        {
            if (TryApplyNickname() == false)
                return;

            if (TryReadPort(_hostPort, out ushort port) == false)
                return;

            if (TryReadMaxPlayers(out int maxPlayers) == false)
                return;

            ShowPending("Starting the session...");
            _session.HostAsync(new HostOptions(_seed.value, port, maxPlayers)).Forget();
        }

        private void OnJoinClicked()
        {
            if (TryApplyNickname() == false)
                return;

            if (TryReadPort(_joinPort, out ushort port) == false)
                return;

            string address = _address.value.Trim();

            if (address.Length == 0)
            {
                _status.text = "Enter the server address.";

                return;
            }

            ShowPending($"Connecting to {address}:{port}...");
            _session.JoinAsync(address, port).Forget();
        }

        private void OnReconnectClicked()
        {
            bool hasLastAddress = string.IsNullOrEmpty(_profile.LastAddress) == false;

            if (hasLastAddress == false)
            {
                _status.text = "There is no previous address yet.";

                return;
            }

            _address.value = _profile.LastAddress;
            _joinPort.value = _profile.LastPort.ToString(CultureInfo.InvariantCulture);
        }

        private void OnQuitClicked()
        {
            Application.Quit();
        }

        private bool TryApplyNickname()
        {
            if (_profile.TryRename(_nickname.value.Trim()))
                return true;

            _status.text = $"Nickname: {NicknameRules.MIN_LENGTH} to {NicknameRules.MAX_LENGTH} letters, digits, or _.";

            return false;
        }

        private bool TryReadPort(TextField field, out ushort port)
        {
            bool isPort = ushort.TryParse(field.value, NumberStyles.None, CultureInfo.InvariantCulture, out port) && port > 0;

            if (isPort == false)
                _status.text = $"Port must be a number from 1 to {ushort.MaxValue}.";

            return isPort;
        }

        private bool TryReadMaxPlayers(out int maxPlayers)
        {
            bool isNumber = int.TryParse(_maxPlayers.value, NumberStyles.None, CultureInfo.InvariantCulture, out maxPlayers);
            bool isInRange = isNumber && maxPlayers >= SessionLimits.MIN_PLAYERS && maxPlayers <= SessionLimits.MAX_PLAYERS;

            if (isInRange == false)
                _status.text = $"Player limit must be a number from {SessionLimits.MIN_PLAYERS} to {SessionLimits.MAX_PLAYERS}.";

            return isInRange;
        }

        private void ShowPending(string text)
        {
            _status.text = text;
            _host.SetEnabled(false);
            _join.SetEnabled(false);
        }
    }
}

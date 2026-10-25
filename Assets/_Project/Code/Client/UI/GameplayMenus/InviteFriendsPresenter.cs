using System.Collections.Generic;
using System.Globalization;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus
{
    public sealed class InviteFriendsPresenter : IInitializable
    {
        private const string SCREEN = "invite-screen";
        private const string OPEN_BUTTON = "invite-open-button";
        private const string STATUS_LABEL = "invite-status";
        private const string ADDRESS_LIST = "invite-addresses";
        private const string LIMIT_LABEL = "invite-limit";
        private const string FEWER_BUTTON = "invite-fewer-button";
        private const string MORE_BUTTON = "invite-more-button";
        private const string BACK_BUTTON = "invite-back-button";
        private const string BUTTON_CLASS = "game-button";
        private const string ADDRESS_CLASS = "game-invite-friends__address";
        private const string ADDRESS_TEXT_CLASS = "game-invite-friends__address-text";
        private const string COPY_BUTTON_CLASS = "game-invite-friends__copy-button";
        private const int LIMIT_STEP = 1;

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly IHostedSession _session;
        private readonly LocalAddressFinder _addressFinder;
        private readonly ServerAddressParser _addressFormat;
        private readonly List<LocalAddress> _addresses = new();

        private MenuScreen _screen;
        private Button _open;
        private Label _status;
        private VisualElement _addressList;
        private Label _limit;

        public InviteFriendsPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            IHostedSession session,
            LocalAddressFinder addressFinder,
            ServerAddressParser addressFormat
        )
        {
            _root = root;
            _screens = screens;
            _session = session;
            _addressFinder = addressFinder;
            _addressFormat = addressFormat;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _open = root.Q<Button>(OPEN_BUTTON);
            _status = root.Q<Label>(STATUS_LABEL);
            _addressList = root.Q(ADDRESS_LIST);
            _limit = root.Q<Label>(LIMIT_LABEL);
            Button back = root.Q<Button>(BACK_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), _open).WithBack(Close);
            _open.clicked += OnOpenClicked;
            root.Q<Button>(FEWER_BUTTON).clicked += () => ChangeLimitBy(-LIMIT_STEP);
            root.Q<Button>(MORE_BUTTON).clicked += () => ChangeLimitBy(LIMIT_STEP);
            back.clicked += Close;
        }

        public void Open()
        {
            ShowAddresses();
            ShowState();
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnOpenClicked()
        {
            _session.ChangeOpenness(_session.IsOpen == false);
            ShowState();
        }

        private void ChangeLimitBy(int change)
        {
            _session.TryChangeMaxPlayers(_session.MaxPlayers + change);
            ShowState();
        }

        private void ShowState()
        {
            _open.text = _session.IsOpen ? "Open to network: On" : "Open to network: Off";
            _status.text = _session.IsOpen
                ? "Friends can join with an address below."
                : "Only you are in this world. Turn it on to let friends join; players already here stay.";
            _limit.text = _session.MaxPlayers.ToString(CultureInfo.InvariantCulture);
        }

        private void ShowAddresses()
        {
            _addressFinder.Find(_addresses);
            _addressList.Clear();

            foreach (LocalAddress address in _addresses)
                _addressList.Add(AddressRow(address));

            if (_addresses.Count == 0)
                _addressList.Add(new Label("No network found. Check the connection or the virtual LAN."));
        }

        private VisualElement AddressRow(LocalAddress address)
        {
            string fullAddress = _addressFormat.Format(address.Address, _session.Port);
            VisualElement row = new VisualElement();
            Label text = new Label($"{fullAddress}  ({address.AdapterName})");
            Button copy = new Button(() => GUIUtility.systemCopyBuffer = fullAddress);
            copy.text = "Copy";
            row.AddToClassList(ADDRESS_CLASS);
            text.AddToClassList(ADDRESS_TEXT_CLASS);
            copy.AddToClassList(BUTTON_CLASS);
            copy.AddToClassList(COPY_BUTTON_CLASS);
            row.Add(text);
            row.Add(copy);

            return row;
        }
    }
}

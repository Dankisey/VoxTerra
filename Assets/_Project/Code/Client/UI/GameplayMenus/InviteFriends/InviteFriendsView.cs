using System;
using System.Collections.Generic;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus.InviteFriends
{
    public sealed class InviteFriendsView : IInitializable, IDisposable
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
        private const string ADAPTER_NAME_CLASS = "game-invite-friends__adapter-name";
        private const string COPY_BUTTON_CLASS = "game-invite-friends__copy-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly InviteFriendsViewModel _viewModel;
        private readonly ElementBinder _binder;

        private MenuScreen _screen;
        private VisualElement _addressList;

        public InviteFriendsView(IMenuRoot root, MenuScreenStack screens, InviteFriendsViewModel viewModel, ElementBinder binder)
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button open = root.Q<Button>(OPEN_BUTTON);
            _addressList = root.Q(ADDRESS_LIST);
            _screen = new MenuScreen(root.Q(SCREEN), open).WithBack(Close);
            _binder.BindText(open, _viewModel.OpenButtonText);
            _binder.BindText(root.Q<Label>(STATUS_LABEL), _viewModel.Status);
            _binder.BindText(root.Q<Label>(LIMIT_LABEL), _viewModel.Limit);
            _binder.Subscribe(_viewModel.Addresses, ShowAddresses);
            open.clicked += _viewModel.ToggleOpen;
            root.Q<Button>(FEWER_BUTTON).clicked += () => _viewModel.TryLowerLimit();
            root.Q<Button>(MORE_BUTTON).clicked += () => _viewModel.TryRaiseLimit();
            root.Q<Button>(BACK_BUTTON).clicked += Close;
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        public void Open()
        {
            _viewModel.Refresh();
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void ShowAddresses(IReadOnlyList<InviteAddress> addresses)
        {
            _addressList.Clear();

            for (int index = 0; index < addresses.Count; index++)
                _addressList.Add(AddressRow(addresses[index]));

            if (addresses.Count == 0)
                _addressList.Add(new Label("No network found. Check the connection or the virtual LAN."));
        }

        private VisualElement AddressRow(InviteAddress address)
        {
            VisualElement row = new VisualElement();
            VisualElement text = new VisualElement();
            Label fullAddress = new Label(address.Address);
            Label adapterName = new Label(address.AdapterName);
            Button copy = new Button(() => _viewModel.CopyToClipboard(address));
            copy.text = "Copy";
            row.AddToClassList(ADDRESS_CLASS);
            text.AddToClassList(ADDRESS_TEXT_CLASS);
            adapterName.AddToClassList(ADAPTER_NAME_CLASS);
            copy.AddToClassList(BUTTON_CLASS);
            copy.AddToClassList(COPY_BUTTON_CLASS);
            text.Add(fullAddress);
            text.Add(adapterName);
            row.Add(text);
            row.Add(copy);

            return row;
        }
    }
}

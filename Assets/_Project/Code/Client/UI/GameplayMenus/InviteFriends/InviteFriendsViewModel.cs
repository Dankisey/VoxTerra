using System;
using System.Collections.Generic;
using System.Globalization;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using R3;
using UnityEngine;

namespace _Project.Code.Client.UI.GameplayMenus.InviteFriends
{
    // The session owns the limit bounds; the shown limit is always read back from it.
    public sealed class InviteFriendsViewModel
    {
        private const int LIMIT_STEP = 1;

        private readonly IHostedSession _session;
        private readonly LocalAddressFinder _addressFinder;
        private readonly ServerAddressParser _addressFormat;
        private readonly List<LocalAddress> _foundAddresses = new();
        private readonly ReactiveProperty<IReadOnlyList<InviteAddress>> _addresses = new(Array.Empty<InviteAddress>());
        private readonly ReactiveProperty<bool> _isOpen = new(false);
        private readonly ReactiveProperty<string> _openButtonText = new(string.Empty);
        private readonly ReactiveProperty<string> _status = new(string.Empty);
        private readonly ReactiveProperty<string> _limit = new(string.Empty);

        public InviteFriendsViewModel(IHostedSession session, LocalAddressFinder addressFinder, ServerAddressParser addressFormat)
        {
            _session = session;
            _addressFinder = addressFinder;
            _addressFormat = addressFormat;
        }

        public ReadOnlyReactiveProperty<IReadOnlyList<InviteAddress>> Addresses => _addresses;
        public ReadOnlyReactiveProperty<bool> IsOpen => _isOpen;
        public ReadOnlyReactiveProperty<string> OpenButtonText => _openButtonText;
        public ReadOnlyReactiveProperty<string> Status => _status;
        public ReadOnlyReactiveProperty<string> Limit => _limit;

        public void Refresh()
        {
            FindAddresses();
            ReadSession();
        }

        public void ToggleOpen()
        {
            _session.ChangeOpenness(_session.IsOpen == false);
            ReadSession();
        }

        public bool TryRaiseLimit()
        {
            return TryChangeLimitBy(LIMIT_STEP);
        }

        public bool TryLowerLimit()
        {
            return TryChangeLimitBy(-LIMIT_STEP);
        }

        public void CopyToClipboard(InviteAddress address)
        {
            GUIUtility.systemCopyBuffer = address.Address;
        }

        private bool TryChangeLimitBy(int change)
        {
            bool isChanged = _session.TryChangeMaxPlayers(_session.MaxPlayers + change);
            ReadSession();

            return isChanged;
        }

        private void ReadSession()
        {
            bool isOpen = _session.IsOpen;
            _isOpen.Value = isOpen;
            _openButtonText.Value = isOpen ? "Open to network: On" : "Open to network: Off";
            _status.Value = isOpen
                ? "Friends can join with an address below."
                : "Only you are in this world. Turn it on to let friends join; players already here stay.";
            _limit.Value = _session.MaxPlayers.ToString(CultureInfo.InvariantCulture);
        }

        private void FindAddresses()
        {
            _addressFinder.Find(_foundAddresses);
            List<InviteAddress> addresses = new(_foundAddresses.Count);

            foreach (LocalAddress found in _foundAddresses)
            {
                string fullAddress = _addressFormat.Format(found.Address, _session.Port);
                addresses.Add(new InviteAddress(fullAddress, found.AdapterName));
            }

            _addresses.Value = addresses;
        }
    }
}

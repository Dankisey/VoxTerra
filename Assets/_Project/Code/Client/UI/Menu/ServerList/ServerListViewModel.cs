using System;
using System.Collections.Generic;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using Cysharp.Threading.Tasks;
using R3;

namespace _Project.Code.Client.UI.Menu.ServerList
{
    public sealed class ServerListViewModel : IDisposable
    {
        public const int NO_SELECTION = -1;

        private readonly SavedServerStore _servers;
        private readonly ServerAddressParser _addresses;
        private readonly ISessionControl _session;
        private readonly ReactiveProperty<IReadOnlyList<string>> _rows = new(Array.Empty<string>());
        private readonly ReactiveProperty<int> _selectedIndex = new(NO_SELECTION);
        private readonly ReactiveProperty<bool> _isJoining = new(false);
        private readonly ReadOnlyReactiveProperty<bool> _hasSelection;
        private readonly IDisposable _serversSubscription;

        public ServerListViewModel(SavedServerStore servers, ServerAddressParser addresses, ISessionControl session)
        {
            _servers = servers;
            _addresses = addresses;
            _session = session;
            _hasSelection = _selectedIndex.Select(index => index != NO_SELECTION).ToReadOnlyReactiveProperty();
            ReadServers();
            _serversSubscription = _servers.Changed.Subscribe(_ => ReadServers());
        }

        public ReadOnlyReactiveProperty<IReadOnlyList<string>> Rows => _rows;
        public ReadOnlyReactiveProperty<int> SelectedIndex => _selectedIndex;
        public ReadOnlyReactiveProperty<bool> HasSelection => _hasSelection;
        public ReadOnlyReactiveProperty<bool> IsJoining => _isJoining;

        public void Dispose()
        {
            _serversSubscription.Dispose();
            _hasSelection.Dispose();
        }

        public void Select(int index)
        {
            _selectedIndex.Value = index;
        }

        public void ClearSelection()
        {
            _selectedIndex.Value = NO_SELECTION;
        }

        public void JoinServerAt(int index)
        {
            Select(index);
            JoinIfSelected();
        }

        public void JoinIfSelected()
        {
            if (_hasSelection.CurrentValue == false)
                return;

            SavedServer server = _servers.Servers[_selectedIndex.CurrentValue];
            _isJoining.Value = true;
            _session.JoinAsync(server.Address, server.Port).Forget();
        }

        public bool TryGetRemoveQuestion(out string question)
        {
            question = string.Empty;

            if (_hasSelection.CurrentValue == false)
                return false;

            string name = _servers.Servers[_selectedIndex.CurrentValue].Name;
            question = $"Remove {name} from the list?";

            return true;
        }

        public void RemoveIfSelected()
        {
            if (_hasSelection.CurrentValue)
                _servers.Remove(_selectedIndex.CurrentValue);
        }

        private void ReadServers()
        {
            List<string> rows = new(_servers.Servers.Count);

            for (int index = 0; index < _servers.Servers.Count; index++)
                rows.Add(RowText(_servers.Servers[index]));

            _rows.Value = rows;
            ClearSelection();
        }

        private string RowText(SavedServer server)
        {
            return server.Name + "\n" + _addresses.Format(server.Address, server.Port);
        }
    }
}

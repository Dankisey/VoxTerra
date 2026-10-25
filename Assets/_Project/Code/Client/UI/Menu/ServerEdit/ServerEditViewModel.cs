using _Project.Code.Client.Meta.Servers;
using R3;

namespace _Project.Code.Client.UI.Menu.ServerEdit
{
    public sealed class ServerEditViewModel
    {
        private const string DEFAULT_NAME = "VoxTerra server";
        private const int NEW_SERVER = -1;

        private readonly SavedServerStore _servers;
        private readonly ServerAddressParser _addresses;
        private readonly ReactiveProperty<string> _title = new(string.Empty);
        private readonly ReactiveProperty<string> _error = new(string.Empty);

        private int _editedIndex = NEW_SERVER;

        public ServerEditViewModel(SavedServerStore servers, ServerAddressParser addresses)
        {
            _servers = servers;
            _addresses = addresses;
        }

        public ReactiveProperty<string> Name { get; } = new(string.Empty);
        public ReactiveProperty<string> Address { get; } = new(string.Empty);
        public ReadOnlyReactiveProperty<string> Title => _title;
        public ReadOnlyReactiveProperty<string> Error => _error;

        public void BeginNewServer()
        {
            Begin("Add server", DEFAULT_NAME, string.Empty, NEW_SERVER);
        }

        public void BeginEdit(int index)
        {
            SavedServer server = _servers.Servers[index];
            Begin("Edit server", server.Name, _addresses.Format(server.Address, server.Port), index);
        }

        public bool TrySave()
        {
            if (_addresses.TryParse(Address.Value, out string address, out ushort port) == false)
            {
                _error.Value = ServerAddressParser.INVALID_ADDRESS_TEXT;

                return false;
            }

            string trimmedName = Name.Value.Trim();
            string name = trimmedName.Length > 0 ? trimmedName : DEFAULT_NAME;
            SavedServer server = new SavedServer(name, address, port);

            if (_editedIndex == NEW_SERVER)
                _servers.Add(server);
            else
                _servers.Replace(_editedIndex, server);

            return true;
        }

        private void Begin(string title, string name, string address, int editedIndex)
        {
            _title.Value = title;
            Name.Value = name;
            Address.Value = address;
            _error.Value = string.Empty;
            _editedIndex = editedIndex;
        }
    }
}

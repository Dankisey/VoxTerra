using System;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    public sealed class ServerEditPresenter : IInitializable
    {
        private const string SCREEN = "server-edit-screen";
        private const string TITLE_LABEL = "server-edit-title";
        private const string NAME_FIELD = "server-name-field";
        private const string ADDRESS_FIELD = "server-address-field";
        private const string ERROR_LABEL = "server-edit-error";
        private const string CANCEL_BUTTON = "server-edit-cancel-button";
        private const string DONE_BUTTON = "server-edit-done-button";
        private const string DEFAULT_NAME = "VoxTerra server";
        private const int NEW_SERVER = -1;

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly SavedServerStore _servers;
        private readonly ServerAddressParser _addresses;

        private MenuScreen _screen;
        private Label _title;
        private TextField _name;
        private TextField _address;
        private Label _error;
        private int _editedIndex;
        private Action _saved;

        public ServerEditPresenter(IMenuRoot root, MenuScreenStack screens, SavedServerStore servers, ServerAddressParser addresses)
        {
            _root = root;
            _screens = screens;
            _servers = servers;
            _addresses = addresses;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _title = root.Q<Label>(TITLE_LABEL);
            _name = root.Q<TextField>(NAME_FIELD);
            _address = root.Q<TextField>(ADDRESS_FIELD);
            _error = root.Q<Label>(ERROR_LABEL);
            _screen = new MenuScreen(root.Q(SCREEN), _name).WithBack(Close);
            root.Q<Button>(CANCEL_BUTTON).clicked += Close;
            root.Q<Button>(DONE_BUTTON).clicked += OnDoneClicked;
        }

        public void OpenForNewServer(Action saved)
        {
            Open("Add server", DEFAULT_NAME, string.Empty, NEW_SERVER, saved);
        }

        public void OpenForEdit(int index, Action saved)
        {
            SavedServer server = _servers.Servers[index];
            Open("Edit server", server.Name, _addresses.Format(server.Address, server.Port), index, saved);
        }

        private void Open(string title, string name, string address, int editedIndex, Action saved)
        {
            _title.text = title;
            _name.value = name;
            _address.value = address;
            _error.text = string.Empty;
            _editedIndex = editedIndex;
            _saved = saved;
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnDoneClicked()
        {
            if (_addresses.TryParse(_address.value, out string address, out ushort port) == false)
            {
                _error.text = ServerAddressParser.INVALID_ADDRESS_TEXT;

                return;
            }

            string trimmedName = _name.value.Trim();
            string name = trimmedName.Length > 0 ? trimmedName : DEFAULT_NAME;
            SavedServer server = new SavedServer(name, address, port);

            if (_editedIndex == NEW_SERVER)
                _servers.Add(server);
            else
                _servers.Replace(_editedIndex, server);

            Close();
            _saved?.Invoke();
        }
    }
}

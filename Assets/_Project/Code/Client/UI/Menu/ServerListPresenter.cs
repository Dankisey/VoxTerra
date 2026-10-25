using System.Collections.Generic;
using _Project.Code.Client.Meta.Servers;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu
{
    // A click or Enter only selects a server; a double click joins it.
    public sealed class ServerListPresenter : IInitializable
    {
        private const string SCREEN = "servers-screen";
        private const string LIST = "server-list";
        private const string EMPTY_LABEL = "server-list-empty";
        private const string JOIN_BUTTON = "servers-join-button";
        private const string DIRECT_BUTTON = "servers-direct-button";
        private const string ADD_BUTTON = "servers-add-button";
        private const string EDIT_BUTTON = "servers-edit-button";
        private const string REMOVE_BUTTON = "servers-remove-button";
        private const string BACK_BUTTON = "servers-back-button";
        private const string BUTTON_CLASS = "game-button";
        private const string ITEM_CLASS = "game-server-list__item";
        private const string SELECTED_CLASS = "game-button--selected";
        private const int NO_SELECTION = -1;
        private const int DOUBLE_CLICK = 2;

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ISessionControl _session;
        private readonly SavedServerStore _servers;
        private readonly ServerAddressParser _addresses;
        private readonly ServerEditPresenter _editor;
        private readonly DirectConnectPresenter _directConnect;
        private readonly ConfirmDialog _confirm;
        private readonly PendingButtonMarker _pending;
        private readonly List<Button> _rows = new();

        private MenuScreen _screen;
        private ScrollView _list;
        private Label _empty;
        private Button _join;
        private Button _edit;
        private Button _remove;
        private int _selectedIndex = NO_SELECTION;

        public ServerListPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            ISessionControl session,
            SavedServerStore servers,
            ServerAddressParser addresses,
            ServerEditPresenter editor,
            DirectConnectPresenter directConnect,
            ConfirmDialog confirm,
            PendingButtonMarker pending
        )
        {
            _root = root;
            _screens = screens;
            _session = session;
            _servers = servers;
            _addresses = addresses;
            _editor = editor;
            _directConnect = directConnect;
            _confirm = confirm;
            _pending = pending;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            _list = root.Q<ScrollView>(LIST);
            _empty = root.Q<Label>(EMPTY_LABEL);
            _join = root.Q<Button>(JOIN_BUTTON);
            _edit = root.Q<Button>(EDIT_BUTTON);
            _remove = root.Q<Button>(REMOVE_BUTTON);
            Button back = root.Q<Button>(BACK_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), back).WithBack(Close);
            _join.clicked += OnJoinClicked;
            _edit.clicked += OnEditClicked;
            _remove.clicked += OnRemoveClicked;
            root.Q<Button>(DIRECT_BUTTON).clicked += _directConnect.Open;
            root.Q<Button>(ADD_BUTTON).clicked += OnAddClicked;
            back.clicked += Close;
        }

        public void Open()
        {
            Rebuild();
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void Rebuild()
        {
            _list.Clear();
            _rows.Clear();

            for (int index = 0; index < _servers.Servers.Count; index++)
                AddRow(index, _servers.Servers[index]);

            _empty.EnableInClassList(MenuScreen.HIDDEN_CLASS, _rows.Count > 0);
            Select(NO_SELECTION);
        }

        private void AddRow(int index, SavedServer server)
        {
            Button row = new Button();
            row.text = server.Name + "\n" + _addresses.Format(server.Address, server.Port);
            row.AddToClassList(BUTTON_CLASS);
            row.AddToClassList(ITEM_CLASS);
            row.clicked += () => Select(index);
            row.RegisterCallback<ClickEvent>(click => JoinIfDoubleClicked(click, index));
            _list.Add(row);
            _rows.Add(row);
        }

        private void Select(int index)
        {
            _selectedIndex = index;

            for (int rowIndex = 0; rowIndex < _rows.Count; rowIndex++)
                _rows[rowIndex].EnableInClassList(SELECTED_CLASS, rowIndex == index);

            bool hasSelection = index != NO_SELECTION;
            _join.SetEnabled(hasSelection);
            _edit.SetEnabled(hasSelection);
            _remove.SetEnabled(hasSelection);
        }

        private void JoinIfDoubleClicked(ClickEvent click, int index)
        {
            if (click.clickCount != DOUBLE_CLICK)
                return;

            Select(index);
            OnJoinClicked();
        }

        private void OnJoinClicked()
        {
            if (_selectedIndex == NO_SELECTION)
                return;

            SavedServer server = _servers.Servers[_selectedIndex];
            _pending.Mark(_join, "Joining...");
            _session.JoinAsync(server.Address, server.Port).Forget();
        }

        private void OnAddClicked()
        {
            _editor.OpenForNewServer(Rebuild);
        }

        private void OnEditClicked()
        {
            if (_selectedIndex != NO_SELECTION)
                _editor.OpenForEdit(_selectedIndex, Rebuild);
        }

        private void OnRemoveClicked()
        {
            if (_selectedIndex == NO_SELECTION)
                return;

            int index = _selectedIndex;
            string name = _servers.Servers[index].Name;
            _confirm.Ask($"Remove {name} from the list?", "Remove", () => RemoveServer(index));
        }

        private void RemoveServer(int index)
        {
            _servers.Remove(index);
            Rebuild();
        }
    }
}

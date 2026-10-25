using System;
using System.Collections.Generic;
using _Project.Code.Client.UI.Menu.DirectConnect;
using _Project.Code.Client.UI.Menu.ServerEdit;
using _Project.Code.Client.UI.Screens;
using R3;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.Menu.ServerList
{
    // A click or Enter only selects a server; a double click joins it.
    public sealed class ServerListView : IInitializable, IDisposable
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
        private const int DOUBLE_CLICK = 2;

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ServerListViewModel _viewModel;
        private readonly ElementBinder _binder;
        private readonly ServerEditView _editor;
        private readonly DirectConnectView _directConnect;
        private readonly ConfirmDialog _confirm;
        private readonly List<Button> _rows = new();

        private MenuScreen _screen;
        private ScrollView _list;

        public ServerListView(
            IMenuRoot root,
            MenuScreenStack screens,
            ServerListViewModel viewModel,
            ElementBinder binder,
            ServerEditView editor,
            DirectConnectView directConnect,
            ConfirmDialog confirm
        )
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
            _editor = editor;
            _directConnect = directConnect;
            _confirm = confirm;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button join = root.Q<Button>(JOIN_BUTTON);
            Button edit = root.Q<Button>(EDIT_BUTTON);
            Button remove = root.Q<Button>(REMOVE_BUTTON);
            Button back = root.Q<Button>(BACK_BUTTON);
            _list = root.Q<ScrollView>(LIST);
            _screen = new MenuScreen(root.Q(SCREEN), back).WithBack(Close);
            _binder.Subscribe(_viewModel.Rows, ShowRows);
            _binder.Subscribe(_viewModel.SelectedIndex, ShowSelection);
            _binder.BindShown(root.Q<Label>(EMPTY_LABEL), _viewModel.Rows.Select(rows => rows.Count == 0));
            _binder.BindEnabled(join, _viewModel.HasSelection);
            _binder.BindEnabled(edit, _viewModel.HasSelection);
            _binder.BindEnabled(remove, _viewModel.HasSelection);
            _binder.BindPending(join, _viewModel.IsJoining, "Joining...");
            join.clicked += _viewModel.JoinIfSelected;
            edit.clicked += OnEditClicked;
            remove.clicked += OnRemoveClicked;
            root.Q<Button>(DIRECT_BUTTON).clicked += _directConnect.Open;
            root.Q<Button>(ADD_BUTTON).clicked += _editor.OpenForNewServer;
            back.clicked += Close;
        }

        public void Dispose()
        {
            _binder.Dispose();
        }

        public void Open()
        {
            _viewModel.ClearSelection();
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void ShowRows(IReadOnlyList<string> rowTexts)
        {
            _list.Clear();
            _rows.Clear();

            for (int index = 0; index < rowTexts.Count; index++)
                AddRow(index, rowTexts[index]);
        }

        private void AddRow(int index, string text)
        {
            Button row = new Button();
            row.text = text;
            row.AddToClassList(BUTTON_CLASS);
            row.AddToClassList(ITEM_CLASS);
            row.clicked += () => _viewModel.Select(index);
            row.RegisterCallback<ClickEvent>(click => JoinIfDoubleClicked(click, index));
            _list.Add(row);
            _rows.Add(row);
        }

        private void ShowSelection(int selectedIndex)
        {
            for (int index = 0; index < _rows.Count; index++)
                _rows[index].EnableInClassList(SELECTED_CLASS, index == selectedIndex);
        }

        private void JoinIfDoubleClicked(ClickEvent click, int index)
        {
            if (click.clickCount == DOUBLE_CLICK)
                _viewModel.JoinServerAt(index);
        }

        private void OnEditClicked()
        {
            if (_viewModel.HasSelection.CurrentValue)
                _editor.OpenForEdit(_viewModel.SelectedIndex.CurrentValue);
        }

        private void OnRemoveClicked()
        {
            if (_viewModel.TryGetRemoveQuestion(out string question))
                _confirm.Ask(question, "Remove", _viewModel.RemoveIfSelected);
        }
    }
}

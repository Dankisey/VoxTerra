using System;
using _Project.Code.Client.UI.GameplayMenus.InviteFriends;
using _Project.Code.Client.UI.Screens;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus.EscapeMenu
{
    public sealed class EscapeMenuView : IInitializable, IDisposable
    {
        private const string SCREEN = "escape-screen";
        private const string RESUME_BUTTON = "resume-button";
        private const string INVITE_BUTTON = "invite-button";
        private const string QUIT_TO_MENU_BUTTON = "quit-to-menu-button";
        private const string QUIT_TO_DESKTOP_BUTTON = "quit-to-desktop-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly EscapeMenuViewModel _viewModel;
        private readonly ElementBinder _binder;
        private readonly InviteFriendsView _invite;
        private readonly ConfirmDialog _confirm;

        private MenuScreen _screen;
        private Button _invitation;

        public EscapeMenuView(
            IMenuRoot root,
            MenuScreenStack screens,
            EscapeMenuViewModel viewModel,
            ElementBinder binder,
            InviteFriendsView invite,
            ConfirmDialog confirm
        )
        {
            _root = root;
            _screens = screens;
            _viewModel = viewModel;
            _binder = binder;
            _invite = invite;
            _confirm = confirm;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button resume = root.Q<Button>(RESUME_BUTTON);
            Button quitToMenu = root.Q<Button>(QUIT_TO_MENU_BUTTON);
            _invitation = root.Q<Button>(INVITE_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), resume).WithBack(Close);
            _binder.BindPending(quitToMenu, _viewModel.IsLeaving, "Leaving...");
            resume.clicked += Close;
            _invitation.clicked += _invite.Open;
            quitToMenu.clicked += OnQuitToMenuClicked;
            root.Q<Button>(QUIT_TO_DESKTOP_BUTTON).clicked += OnQuitToDesktopClicked;
            _screens.BackPressedWithoutScreen += Open;
        }

        public void Dispose()
        {
            _screens.BackPressedWithoutScreen -= Open;
            _binder.Dispose();
        }

        private void Open()
        {
            _invitation.EnableInClassList(MenuScreen.HIDDEN_CLASS, _viewModel.CanInvite == false);
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnQuitToMenuClicked()
        {
            ConfirmIfOthersWouldLeave("Quit to Menu", _viewModel.QuitToMenu);
        }

        private void OnQuitToDesktopClicked()
        {
            ConfirmIfOthersWouldLeave("Quit to Desktop", _viewModel.QuitToDesktop);
        }

        private void ConfirmIfOthersWouldLeave(string acceptText, Action quit)
        {
            if (_viewModel.TryGetDisconnectWarning(out string warning))
                _confirm.Ask(warning, acceptText, quit);
            else
                quit();
        }
    }
}

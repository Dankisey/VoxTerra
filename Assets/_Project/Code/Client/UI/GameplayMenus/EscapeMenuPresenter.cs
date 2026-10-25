using System;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Client.UI.Screens;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace _Project.Code.Client.UI.GameplayMenus
{
    // The world keeps running while the menu is open: the game has no pause.
    public sealed class EscapeMenuPresenter : IInitializable, IDisposable
    {
        private const string SCREEN = "escape-screen";
        private const string RESUME_BUTTON = "resume-button";
        private const string INVITE_BUTTON = "invite-button";
        private const string QUIT_TO_MENU_BUTTON = "quit-to-menu-button";
        private const string QUIT_TO_DESKTOP_BUTTON = "quit-to-desktop-button";

        private readonly IMenuRoot _root;
        private readonly MenuScreenStack _screens;
        private readonly ISessionControl _session;
        private readonly IHostedSession _hostedSession;
        private readonly InviteFriendsPresenter _invite;
        private readonly ConfirmDialog _confirm;
        private readonly PendingButtonMarker _pending;

        private MenuScreen _screen;
        private Button _invitation;
        private Button _quitToMenu;

        public EscapeMenuPresenter(
            IMenuRoot root,
            MenuScreenStack screens,
            ISessionControl session,
            IHostedSession hostedSession,
            InviteFriendsPresenter invite,
            ConfirmDialog confirm,
            PendingButtonMarker pending
        )
        {
            _root = root;
            _screens = screens;
            _session = session;
            _hostedSession = hostedSession;
            _invite = invite;
            _confirm = confirm;
            _pending = pending;
        }

        public void Initialize()
        {
            VisualElement root = _root.Root;
            Button resume = root.Q<Button>(RESUME_BUTTON);
            _invitation = root.Q<Button>(INVITE_BUTTON);
            _quitToMenu = root.Q<Button>(QUIT_TO_MENU_BUTTON);
            _screen = new MenuScreen(root.Q(SCREEN), resume).WithBack(Close);
            resume.clicked += Close;
            _invitation.clicked += _invite.Open;
            _quitToMenu.clicked += OnQuitToMenuClicked;
            root.Q<Button>(QUIT_TO_DESKTOP_BUTTON).clicked += OnQuitToDesktopClicked;
            _screens.BackPressedWithoutScreen += Open;
        }

        public void Dispose()
        {
            _screens.BackPressedWithoutScreen -= Open;
        }

        private void Open()
        {
            _invitation.EnableInClassList(MenuScreen.HIDDEN_CLASS, _hostedSession.IsHosting == false);
            _screens.Open(_screen);
        }

        private void Close()
        {
            _screens.Close(_screen);
        }

        private void OnQuitToMenuClicked()
        {
            ConfirmIfOthersWouldLeave("Quit to Menu", QuitToMenu);
        }

        private void OnQuitToDesktopClicked()
        {
            ConfirmIfOthersWouldLeave("Quit to Desktop", Application.Quit);
        }

        private void QuitToMenu()
        {
            _pending.Mark(_quitToMenu, "Leaving...");
            _session.LeaveAsync().Forget();
        }

        private void ConfirmIfOthersWouldLeave(string acceptText, Action quit)
        {
            int otherPlayers = _hostedSession.IsHosting ? _hostedSession.OtherPlayerCount : 0;

            if (otherPlayers == 0)
            {
                quit();

                return;
            }

            string players = otherPlayers == 1 ? "1 player" : $"{otherPlayers} players";
            _confirm.Ask($"You are the host. {players} will be disconnected.", acceptText, quit);
        }
    }
}

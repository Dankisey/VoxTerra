using _Project.Code.Client.Meta.Session;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

namespace _Project.Code.Client.UI.GameplayMenus.EscapeMenu
{
    // The world keeps running while the menu is open: the game has no pause.
    public sealed class EscapeMenuViewModel
    {
        private readonly ISessionControl _session;
        private readonly IHostedSession _hostedSession;
        private readonly ReactiveProperty<bool> _isLeaving = new(false);

        public EscapeMenuViewModel(ISessionControl session, IHostedSession hostedSession)
        {
            _session = session;
            _hostedSession = hostedSession;
        }

        public bool CanInvite => _hostedSession.IsHosting;
        public ReadOnlyReactiveProperty<bool> IsLeaving => _isLeaving;

        public bool TryGetDisconnectWarning(out string warning)
        {
            int otherPlayers = _hostedSession.IsHosting ? _hostedSession.OtherPlayerCount : 0;
            warning = string.Empty;

            if (otherPlayers == 0)
                return false;

            string players = otherPlayers == 1 ? "1 player" : $"{otherPlayers} players";
            warning = $"You are the host. {players} will be disconnected.";

            return true;
        }

        public void QuitToMenu()
        {
            _isLeaving.Value = true;
            _session.LeaveAsync().Forget();
        }

        public void QuitToDesktop()
        {
            Application.Quit();
        }
    }
}

using _Project.Code.Client.Meta.Session;
using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Tests.UI.Screens
{
    // Applies the same limit bounds as the server session settings.
    public sealed class TestHostedSession : IHostedSession
    {
        public bool IsHosting => true;
        public bool IsOpen { get; private set; }
        public ushort Port => SessionLimits.DEFAULT_PORT;
        public int MaxPlayers { get; private set; } = SessionLimits.DEFAULT_MAX_PLAYERS;
        public int OtherPlayerCount => 0;

        public void ChangeOpenness(bool isOpen)
        {
            IsOpen = isOpen;
        }

        public bool TryChangeMaxPlayers(int maxPlayers)
        {
            bool isInBounds = maxPlayers >= SessionLimits.MIN_PLAYERS && maxPlayers <= SessionLimits.MAX_PLAYERS;

            if (isInBounds)
                MaxPlayers = maxPlayers;

            return isInBounds;
        }
    }
}

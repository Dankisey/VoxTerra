using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Server.Net.Session
{
    // The host changes the player limit and openness during the session; each join reads the current values.
    public sealed class ServerSessionSettings
    {
        public int Seed { get; private set; }
        public ushort Port { get; private set; } = SessionLimits.DEFAULT_PORT;
        public int MaxPlayers { get; private set; } = SessionLimits.DEFAULT_MAX_PLAYERS;
        public bool IsOpen { get; private set; }

        public void Assign(int seed, int maxPlayers, bool isOpen)
        {
            Seed = seed;
            MaxPlayers = maxPlayers;
            IsOpen = isOpen;
        }

        public void AssignPort(ushort port)
        {
            Port = port;
        }

        public void ChangeOpenness(bool isOpen)
        {
            IsOpen = isOpen;
        }

        public bool TryChangeMaxPlayers(int maxPlayers)
        {
            bool isInRange = maxPlayers >= SessionLimits.MIN_PLAYERS && maxPlayers <= SessionLimits.MAX_PLAYERS;

            if (isInRange)
                MaxPlayers = maxPlayers;

            return isInRange;
        }
    }
}

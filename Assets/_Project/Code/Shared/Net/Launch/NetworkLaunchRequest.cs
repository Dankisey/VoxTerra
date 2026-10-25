using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Shared.Net.Launch
{
    public readonly struct NetworkLaunchRequest
    {
        public NetworkLaunchRequest(NetworkLaunchMode mode, string address)
            : this(mode, address, SessionLimits.DEFAULT_PORT, null, SessionLimits.DEFAULT_MAX_PLAYERS)
        {
        }

        private NetworkLaunchRequest(NetworkLaunchMode mode, string address, ushort port, string seedText, int maxPlayers)
        {
            Mode = mode;
            Address = address;
            Port = port;
            SeedText = seedText;
            MaxPlayers = maxPlayers;
        }

        public NetworkLaunchMode Mode { get; }
        public string Address { get; }
        public ushort Port { get; }
        public string SeedText { get; }
        public int MaxPlayers { get; }

        public NetworkLaunchRequest WithPort(ushort port)
        {
            return new NetworkLaunchRequest(Mode, Address, port, SeedText, MaxPlayers);
        }

        public NetworkLaunchRequest WithSeedText(string seedText)
        {
            return new NetworkLaunchRequest(Mode, Address, Port, seedText, MaxPlayers);
        }

        public NetworkLaunchRequest WithMaxPlayers(int maxPlayers)
        {
            return new NetworkLaunchRequest(Mode, Address, Port, SeedText, maxPlayers);
        }
    }
}

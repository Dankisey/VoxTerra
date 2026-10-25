using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Server.Net.Session
{
    public sealed class ServerSessionSettings
    {
        public int Seed { get; private set; }
        public int MaxPlayers { get; private set; } = SessionLimits.DEFAULT_MAX_PLAYERS;

        public void Assign(int seed, int maxPlayers)
        {
            Seed = seed;
            MaxPlayers = maxPlayers;
        }
    }
}

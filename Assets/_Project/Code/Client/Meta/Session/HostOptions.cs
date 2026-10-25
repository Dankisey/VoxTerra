namespace _Project.Code.Client.Meta.Session
{
    public readonly struct HostOptions
    {
        public HostOptions(string seedText, ushort port, int maxPlayers)
        {
            SeedText = seedText;
            Port = port;
            MaxPlayers = maxPlayers;
        }

        public string SeedText { get; }
        public ushort Port { get; }
        public int MaxPlayers { get; }
    }
}

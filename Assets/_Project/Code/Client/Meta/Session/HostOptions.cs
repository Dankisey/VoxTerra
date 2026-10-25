namespace _Project.Code.Client.Meta.Session
{
    public readonly struct HostOptions
    {
        public HostOptions(string seedText, ushort port, int maxPlayers, bool isOpen)
        {
            SeedText = seedText;
            Port = port;
            MaxPlayers = maxPlayers;
            IsOpen = isOpen;
        }

        public string SeedText { get; }
        public ushort Port { get; }
        public int MaxPlayers { get; }
        public bool IsOpen { get; }
    }
}

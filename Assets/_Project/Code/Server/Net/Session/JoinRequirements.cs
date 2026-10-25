namespace _Project.Code.Server.Net.Session
{
    public readonly struct JoinRequirements
    {
        public JoinRequirements(string buildVersion, ulong schemaFingerprint, ulong combatContentHash, int maxPlayers, bool isOpen)
        {
            BuildVersion = buildVersion;
            SchemaFingerprint = schemaFingerprint;
            CombatContentHash = combatContentHash;
            MaxPlayers = maxPlayers;
            IsOpen = isOpen;
        }

        public string BuildVersion { get; }
        public ulong SchemaFingerprint { get; }
        public ulong CombatContentHash { get; }
        public int MaxPlayers { get; }
        public bool IsOpen { get; }
    }
}

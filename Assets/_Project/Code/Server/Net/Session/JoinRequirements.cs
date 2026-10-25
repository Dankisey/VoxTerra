namespace _Project.Code.Server.Net.Session
{
    public readonly struct JoinRequirements
    {
        public JoinRequirements(string buildVersion, ulong schemaFingerprint, ulong combatContentHash, int maxPlayers)
        {
            BuildVersion = buildVersion;
            SchemaFingerprint = schemaFingerprint;
            CombatContentHash = combatContentHash;
            MaxPlayers = maxPlayers;
        }

        public string BuildVersion { get; }
        public ulong SchemaFingerprint { get; }
        public ulong CombatContentHash { get; }
        public int MaxPlayers { get; }
    }
}

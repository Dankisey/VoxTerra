using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct JoinRequestMessage : IBroadcast
    {
        public readonly string BuildVersion;
        public readonly ulong SchemaFingerprint;
        public readonly ulong CombatContentHash;
        public readonly string ProfileId;
        public readonly string Nickname;
        public readonly ulong ProcessKey;

        public JoinRequestMessage(string buildVersion, ulong schemaFingerprint, ulong combatContentHash, string profileId, string nickname)
            : this(buildVersion, schemaFingerprint, combatContentHash, profileId, nickname, 0UL)
        {
        }

        private JoinRequestMessage(string buildVersion, ulong schemaFingerprint, ulong combatContentHash, string profileId, string nickname, ulong processKey)
        {
            BuildVersion = buildVersion;
            SchemaFingerprint = schemaFingerprint;
            CombatContentHash = combatContentHash;
            ProfileId = profileId;
            Nickname = nickname;
            ProcessKey = processKey;
        }

        public JoinRequestMessage WithProcessKey(ulong processKey)
        {
            return new JoinRequestMessage(BuildVersion, SchemaFingerprint, CombatContentHash, ProfileId, Nickname, processKey);
        }
    }
}

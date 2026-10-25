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

        public JoinRequestMessage(string buildVersion, ulong schemaFingerprint, ulong combatContentHash, string profileId, string nickname)
        {
            BuildVersion = buildVersion;
            SchemaFingerprint = schemaFingerprint;
            CombatContentHash = combatContentHash;
            ProfileId = profileId;
            Nickname = nickname;
        }
    }
}

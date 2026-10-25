using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Messages
{
    public static class JoinRequestMessageSerializer
    {
        private const int PROCESS_KEY_BYTES = sizeof(ulong);

        public static void WriteJoinRequestMessage(this Writer writer, JoinRequestMessage value)
        {
            writer.WriteString(value.BuildVersion);
            writer.WriteUInt64(value.SchemaFingerprint);
            writer.WriteUInt64(value.CombatContentHash);
            writer.WriteString(value.ProfileId);
            writer.WriteString(value.Nickname);
            writer.WriteUInt64(value.ProcessKey);
        }

        // The process key comes last and is optional, so a request from an older build still reaches the version check.
        public static JoinRequestMessage ReadJoinRequestMessage(this Reader reader)
        {
            string buildVersion = reader.ReadStringAllocated();
            ulong schemaFingerprint = reader.ReadUInt64();
            ulong combatContentHash = reader.ReadUInt64();
            string profileId = reader.ReadStringAllocated();
            string nickname = reader.ReadStringAllocated();
            bool hasProcessKey = reader.Remaining >= PROCESS_KEY_BYTES;
            ulong processKey = hasProcessKey ? reader.ReadUInt64() : 0UL;
            JoinRequestMessage request = new(buildVersion, schemaFingerprint, combatContentHash, profileId, nickname);

            return request.WithProcessKey(processKey);
        }
    }
}

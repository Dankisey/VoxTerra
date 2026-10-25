using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Messages
{
    public static class JoinRequestMessageSerializer
    {
        public static void WriteJoinRequestMessage(this Writer writer, JoinRequestMessage value)
        {
            writer.WriteString(value.BuildVersion);
            writer.WriteUInt64(value.SchemaFingerprint);
            writer.WriteUInt64(value.CombatContentHash);
            writer.WriteString(value.ProfileId);
            writer.WriteString(value.Nickname);
        }

        public static JoinRequestMessage ReadJoinRequestMessage(this Reader reader)
        {
            string buildVersion = reader.ReadStringAllocated();
            ulong schemaFingerprint = reader.ReadUInt64();
            ulong combatContentHash = reader.ReadUInt64();
            string profileId = reader.ReadStringAllocated();
            string nickname = reader.ReadStringAllocated();

            return new JoinRequestMessage(buildVersion, schemaFingerprint, combatContentHash, profileId, nickname);
        }
    }
}

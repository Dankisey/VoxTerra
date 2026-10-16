using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Messages
{
    public static class ZoneRemovedMessageSerializer
    {
        public static void WriteZoneRemovedMessage(this Writer writer, ZoneRemovedMessage value)
        {
            writer.WriteUInt32(value.Key);
        }

        public static ZoneRemovedMessage ReadZoneRemovedMessage(this Reader reader)
        {
            return new ZoneRemovedMessage(reader.ReadUInt32());
        }
    }
}

using _Project.Code.Shared.Net.Session;
using FishNet.Serializing;

namespace _Project.Code.Shared.Net.Messages
{
    public static class JoinRejectedMessageSerializer
    {
        public static void WriteJoinRejectedMessage(this Writer writer, JoinRejectedMessage value)
        {
            writer.WriteUInt8Unpacked((byte)value.Reason);
            writer.WriteString(value.ServerBuildVersion);
        }

        public static JoinRejectedMessage ReadJoinRejectedMessage(this Reader reader)
        {
            JoinRejection reason = (JoinRejection)reader.ReadUInt8Unpacked();
            string serverBuildVersion = reader.ReadStringAllocated();

            return new JoinRejectedMessage(reason, serverBuildVersion);
        }
    }
}

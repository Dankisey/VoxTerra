using _Project.Code.Shared.Net.Session;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct JoinRejectedMessage : IBroadcast
    {
        public readonly JoinRejection Reason;
        public readonly string ServerBuildVersion;

        public JoinRejectedMessage(JoinRejection reason, string serverBuildVersion)
        {
            Reason = reason;
            ServerBuildVersion = serverBuildVersion;
        }
    }
}

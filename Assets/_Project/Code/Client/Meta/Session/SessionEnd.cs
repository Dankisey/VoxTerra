using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Client.Meta.Session
{
    public readonly struct SessionEnd
    {
        public SessionEnd(SessionEndReason reason)
            : this(reason, JoinRejection.None, null)
        {
        }

        public SessionEnd(SessionEndReason reason, JoinRejection rejection, string serverBuildVersion)
        {
            Reason = reason;
            Rejection = rejection;
            ServerBuildVersion = serverBuildVersion;
        }

        public SessionEndReason Reason { get; }
        public JoinRejection Rejection { get; }
        public string ServerBuildVersion { get; }
    }
}

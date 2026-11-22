using EndedSession = _Project.Code.Client.Meta.Session.SessionEnd;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Shared.Net.Session;

namespace _Project.Code.Client.UI.Menu.SessionEnd
{
    public sealed class SessionEndText
    {
        public string Describe(in EndedSession end, string localBuildVersion)
        {
            switch (end.Reason)
            {
                case SessionEndReason.HostClosed:
                    return "Host closed the session.";

                case SessionEndReason.ConnectionLost:
                    return "Connection lost.";

                case SessionEndReason.NoAnswer:
                    return "The server did not answer.";

                case SessionEndReason.StartFailed:
                    return "The server could not start. Is the port already in use?";

                case SessionEndReason.LocalContentInvalid:
                    return "Your game content is broken. See the log.";

                case SessionEndReason.LocalConnectionFailed:
                    return "Could not open a network connection on this PC. See the log.";

                case SessionEndReason.StartError:
                    return "Could not start the session. See the log.";

                case SessionEndReason.Rejected:
                    return DescribeRejection(end, localBuildVersion);

                default:
                    return string.Empty;
            }
        }

        private string DescribeRejection(in EndedSession end, string localBuildVersion)
        {
            switch (end.Rejection)
            {
                case JoinRejection.BuildVersion:
                    return $"Version mismatch: server {end.ServerBuildVersion}, yours {localBuildVersion}.";

                case JoinRejection.ReplicationSchema:
                    return $"Version mismatch: network data differs. Server {end.ServerBuildVersion}, yours {localBuildVersion}.";

                case JoinRejection.CombatContent:
                    return $"Version mismatch: combat content differs. Server {end.ServerBuildVersion}, yours {localBuildVersion}.";

                case JoinRejection.AlreadyConnected:
                    return "Already connected: this profile is still in the session.";

                case JoinRejection.ServerFull:
                    return "Server full.";

                case JoinRejection.InvalidNickname:
                    return "The server did not accept your nickname.";

                case JoinRejection.InvalidProfile:
                    return "The server did not accept your profile.";

                case JoinRejection.SessionNotOpen:
                    return "This world is not open yet. Ask the host to open it: pause menu, Invite friends.";

                default:
                    return "The server refused the connection.";
            }
        }
    }
}

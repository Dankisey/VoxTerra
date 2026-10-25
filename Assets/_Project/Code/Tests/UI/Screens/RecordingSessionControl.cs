using System.Threading;
using _Project.Code.Client.Meta.Session;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Tests.UI.Screens
{
    public sealed class RecordingSessionControl : ISessionControl
    {
        public bool IsBusy => false;
        public bool IsJoining => false;
        public bool CanReconnect => false;
        public SessionEnd LastEnd => default;
        public int JoinCount { get; private set; }
        public string JoinedAddress { get; private set; }
        public ushort JoinedPort { get; private set; }

        public UniTask HostAsync(HostOptions options, CancellationToken cancellationToken = default)
        {
            return UniTask.CompletedTask;
        }

        public UniTask JoinAsync(string address, ushort port, CancellationToken cancellationToken = default)
        {
            JoinCount++;
            JoinedAddress = address;
            JoinedPort = port;

            return UniTask.CompletedTask;
        }

        public UniTask LeaveAsync(CancellationToken cancellationToken = default)
        {
            return UniTask.CompletedTask;
        }

        public void CancelJoin()
        {
        }
    }
}

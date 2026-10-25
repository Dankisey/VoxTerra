using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Project.Code.Client.Meta.Session
{
    // Client UI cannot see EntryPoint, where the session coordinator lives.
    public interface ISessionControl
    {
        bool IsBusy { get; }
        bool IsJoining { get; }
        bool CanReconnect { get; }
        SessionEnd LastEnd { get; }

        UniTask HostAsync(HostOptions options, CancellationToken cancellationToken = default);
        UniTask JoinAsync(string address, ushort port, CancellationToken cancellationToken = default);
        UniTask LeaveAsync(CancellationToken cancellationToken = default);
        void CancelJoin();
    }
}

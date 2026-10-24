namespace _Project.Code.Shared.Net.Launch
{
    public interface INetworkLauncher
    {
        bool IsIdle { get; }

        bool TryStartServer();
        bool TryStartHost();
        bool TryJoin(string address);
    }
}

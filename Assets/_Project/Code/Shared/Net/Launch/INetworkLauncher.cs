namespace _Project.Code.Shared.Net.Launch
{
    /// <summary>Запуск соединения без зависимости вызывающего кода от FishNet и ввода.</summary>
    public interface INetworkLauncher
    {
        bool IsIdle { get; }

        bool TryStartServer();
        bool TryStartHost();
        bool TryJoin(string address);
    }
}

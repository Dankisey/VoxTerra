namespace _Project.Code.Client.Meta.Session
{
    public interface IHostedSession
    {
        bool IsHosting { get; }
        bool IsOpen { get; }
        ushort Port { get; }
        int MaxPlayers { get; }
        int OtherPlayerCount { get; }

        void ChangeOpenness(bool isOpen);
        bool TryChangeMaxPlayers(int maxPlayers);
    }
}

using System;
using _Project.Code.Shared.Net.Launch;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>Автоматический запуск сети после инициализации игрового состава.</summary>
    public sealed class NetworkStartup : IInitializable
    {
        private readonly INetworkLauncher _launcher;
        private readonly NetworkLaunchArguments _arguments;

        public NetworkStartup(INetworkLauncher launcher, NetworkLaunchArguments arguments)
        {
            _launcher = launcher;
            _arguments = arguments;
        }

        public void Initialize()
        {
#if UNITY_SERVER && !UNITY_EDITOR
            const bool IS_SERVER_BUILD = true;
#else
            const bool IS_SERVER_BUILD = false;
#endif
            NetworkLaunchRequest request = _arguments.Read(Environment.GetCommandLineArgs(), IS_SERVER_BUILD);

            if (_launcher.IsIdle == false)
                return;

            switch (request.Mode)
            {
                case NetworkLaunchMode.Server:
                    _launcher.TryStartServer();
                    break;

                case NetworkLaunchMode.Host:
                    _launcher.TryStartHost();
                    break;

                case NetworkLaunchMode.Client:
                    _launcher.TryJoin(request.Address);
                    break;
            }
        }
    }
}

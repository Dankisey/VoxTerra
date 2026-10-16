using System;
using _Project.Code.Shared.Net.Launch;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// Исполняет запрос запуска сети и подключает клиента хоста после готовности сервера.
    /// </summary>
    /// <remarks>Возвращаемый bool подтверждает запрос запуска; готовность определяет событие транспорта.</remarks>
    public sealed class NetworkLauncher : INetworkLauncher, IInitializable, IDisposable
    {
        private readonly NetworkManager _network;

        private bool _isInitialized;
        private bool _hostRequested;

        public NetworkLauncher(NetworkManager network)
        {
            _network = network;
        }

        /// <remarks>Started ещё false во время запуска; повторный запрос в этот момент перезапускает транспорт.</remarks>
        public bool IsIdle
        {
            get
            {
                if (_isInitialized == false || _hostRequested)
                    return false;

                Transport transport = _network.TransportManager.Transport;
                bool isServerStopped = transport.GetConnectionState(true) == LocalConnectionState.Stopped;
                bool isClientStopped = transport.GetConnectionState(false) == LocalConnectionState.Stopped;

                return isServerStopped && isClientStopped;
            }
        }

        public void Initialize()
        {
            if (_isInitialized)
                return;

            _network.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _isInitialized = true;
        }

        public void Dispose()
        {
            if (_isInitialized)
                _network.ServerManager.OnServerConnectionState -= OnServerConnectionState;

            _isInitialized = false;
            _hostRequested = false;
        }

        public bool TryStartServer()
        {
            if (IsIdle == false)
                return false;

            return _network.ServerManager.StartConnection();
        }

        public bool TryStartHost()
        {
#if UNITY_SERVER
            return false;
#else
            if (IsIdle == false)
                return false;

            _hostRequested = true;

            try
            {
                bool requested = _network.ServerManager.StartConnection();

                if (requested == false)
                    _hostRequested = false;

                return requested;
            }
            catch
            {
                _hostRequested = false;
                _network.ServerManager.StopConnection(true);
                throw;
            }
#endif
        }

        public bool TryJoin(string address)
        {
#if UNITY_SERVER
            return false;
#else
            if (IsIdle == false)
                return false;

            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("A server address is required.", nameof(address));

            try
            {
                return _network.ClientManager.StartConnection(address);
            }
            catch
            {
                _network.ClientManager.StopConnection();
                throw;
            }
#endif
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (_hostRequested == false)
                return;

            if (args.ConnectionState == LocalConnectionState.Started)
            {
                _hostRequested = false;
                StartHostClient();
            }
            else
            {
                bool hasStopped = args.ConnectionState == LocalConnectionState.Stopping || args.ConnectionState == LocalConnectionState.Stopped;

                if (hasStopped)
                    _hostRequested = false;
            }
        }

        private void StartHostClient()
        {
#if !UNITY_SERVER
            try
            {
                if (_network.ClientManager.StartConnection(NetworkLaunchArguments.LOCAL_ADDRESS) == false)
                    _network.ServerManager.StopConnection(true);
            }
            catch
            {
                _network.ClientManager.StopConnection();
                _network.ServerManager.StopConnection(true);
                throw;
            }
#endif
        }
    }
}

using System;
using System.Threading;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Server.Net.Session;
using _Project.Code.Shared.Net.Launch;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using Cysharp.Threading.Tasks;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Timing;
using FishNet.Transporting;
using UnityEngine;

namespace _Project.Code.EntryPoint.Session
{
    // Every role loads Gameplay before networking starts, so the session services answer the handshake.
    public sealed class SessionCoordinator : ISessionControl, IHostedSession, IDisposable
    {
        private const float JOIN_ANSWER_TIMEOUT_SECONDS = 15f;
        private const int CLOSE_MESSAGE_TICKS = 2;
        private const int HOST_PORT_ATTEMPTS = 10;

        private readonly NetworkManagerLoader _networkLoader;
        private readonly GameplaySceneLoader _gameplay;
        private readonly MenuSceneLoader _menu;
        private readonly NetworkConnectionStarter _connections;
        private readonly ServerSessionSettings _serverSettings;
        private readonly SessionEndNotice _endNotice;
        private readonly PlayerProfileStore _profile;
        private readonly WorldSeedTextReader _seedTexts;
        private readonly CancellationTokenSource _lifetime = new();

        private SessionPhase _phase = SessionPhase.Idle;
        private bool _isDedicatedServer;
        private bool _isJoinSession;
        private CancellationTokenSource _joinCancellation;

        public SessionCoordinator(
            NetworkManagerLoader networkLoader,
            GameplaySceneLoader gameplay,
            MenuSceneLoader menu,
            NetworkConnectionStarter connections,
            ServerSessionSettings serverSettings,
            SessionEndNotice endNotice,
            PlayerProfileStore profile,
            WorldSeedTextReader seedTexts
        )
        {
            _networkLoader = networkLoader;
            _gameplay = gameplay;
            _menu = menu;
            _connections = connections;
            _serverSettings = serverSettings;
            _endNotice = endNotice;
            _profile = profile;
            _seedTexts = seedTexts;
        }

        public bool IsBusy => _phase != SessionPhase.Menu;
        public bool IsJoining => _phase == SessionPhase.Starting && _isJoinSession;
        public bool CanReconnect { get; private set; }
        public SessionEnd LastEnd { get; private set; }

        public bool IsHosting => _phase == SessionPhase.Playing && _isDedicatedServer == false && Network.IsServerStarted;
        public bool IsOpen => _serverSettings.IsOpen;
        public ushort Port => _serverSettings.Port;
        public int MaxPlayers => _serverSettings.MaxPlayers;
        public int OtherPlayerCount => CountOtherPlayers();

        private NetworkManager Network => _networkLoader.Network;

        public async UniTask StartAsync(NetworkLaunchRequest request, CancellationToken cancellationToken)
        {
            Network.ClientManager.OnClientConnectionState += OnClientConnectionState;
            Network.ServerManager.OnServerConnectionState += OnServerConnectionState;

            switch (request.Mode)
            {
                case NetworkLaunchMode.Server:
                    await ServeAsync(request, cancellationToken);
                    break;

                case NetworkLaunchMode.Host:
                    _phase = SessionPhase.Menu;
                    // The command-line host is a test shortcut for a second window started with -connect.
                    await HostAsync(new HostOptions(request.SeedText, request.Port, request.MaxPlayers, isOpen: true), cancellationToken);
                    break;

                case NetworkLaunchMode.Client:
                    _phase = SessionPhase.Menu;
                    await JoinAsync(request.Address, request.Port, cancellationToken);
                    break;

                default:
                    await ShowMenuAsync(cancellationToken);
                    break;
            }
        }

        public async UniTask HostAsync(HostOptions options, CancellationToken cancellationToken = default)
        {
            if (_phase != SessionPhase.Menu)
                return;

            _phase = SessionPhase.Starting;
            _isJoinSession = false;
            _endNotice.Clear();
            int seed = SeedOf(options.SeedText);
            _serverSettings.Assign(seed, options.MaxPlayers, options.IsOpen);
            Debug.Log($"[Session] Hosting, seed {seed}, up to {options.MaxPlayers} players, open: {options.IsOpen}.");

            try
            {
                await EnterGameplayAsync(cancellationToken);

                if (await TryStartServerOnFreePortAsync(options.Port, cancellationToken) == false)
                {
                    await EndAsync(new SessionEnd(SessionEndReason.StartFailed), cancellationToken);

                    return;
                }

                await ConnectAsync(NetworkLaunchArguments.LOCAL_ADDRESS, _serverSettings.Port, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await EndAfterStartErrorAsync(exception, cancellationToken);
            }
        }

        public async UniTask JoinAsync(string address, ushort port, CancellationToken cancellationToken = default)
        {
            if (_phase != SessionPhase.Menu)
                return;

            _phase = SessionPhase.Starting;
            _isJoinSession = true;
            _endNotice.Clear();
            _profile.RememberAddress(address, port);
            Debug.Log($"[Session] Joining {address}:{port}.");
            _joinCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            try
            {
                await EnterGameplayAsync(cancellationToken);
                await ConnectAsync(address, port, _joinCancellation.Token);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested == false)
            {
                Debug.Log("[Session] Join cancelled.");
                await EndAsync(new SessionEnd(SessionEndReason.Left), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await EndAfterStartErrorAsync(exception, cancellationToken);
            }
            finally
            {
                _joinCancellation.Dispose();
                _joinCancellation = null;
            }
        }

        public void CancelJoin()
        {
            bool canCancel = IsJoining && _joinCancellation != null;

            if (canCancel)
                _joinCancellation.Cancel();
        }

        public void ChangeOpenness(bool isOpen)
        {
            if (IsHosting == false)
                return;

            _serverSettings.ChangeOpenness(isOpen);
            Debug.Log($"[Session] Open to other players: {isOpen}.");
        }

        public bool TryChangeMaxPlayers(int maxPlayers)
        {
            return IsHosting && _serverSettings.TryChangeMaxPlayers(maxPlayers);
        }

        public async UniTask LeaveAsync(CancellationToken cancellationToken = default)
        {
            if (_phase != SessionPhase.Playing)
                return;

            await EndAsync(new SessionEnd(SessionEndReason.Left), cancellationToken);
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();

            bool hasNetwork = Network != null;

            if (hasNetwork == false)
                return;

            Network.ClientManager.OnClientConnectionState -= OnClientConnectionState;
            Network.ServerManager.OnServerConnectionState -= OnServerConnectionState;
        }

        private async UniTask ServeAsync(NetworkLaunchRequest request, CancellationToken cancellationToken)
        {
            _isDedicatedServer = true;
            _phase = SessionPhase.Starting;
            int seed = SeedOf(request.SeedText);
            _serverSettings.Assign(seed, request.MaxPlayers, isOpen: true);
            _serverSettings.AssignPort(request.Port);
            Debug.Log($"[Session] Dedicated server on port {request.Port}, seed {seed}, up to {request.MaxPlayers} players.");

            await _gameplay.LoadAsync(cancellationToken);

            if (await _connections.TryStartServerAsync(Network, request.Port, cancellationToken) == false)
            {
                Debug.LogError($"[Session] The server could not start on port {request.Port}.");
                Application.Quit(1);

                return;
            }

            _phase = SessionPhase.Playing;
        }

        private async UniTask EnterGameplayAsync(CancellationToken cancellationToken)
        {
            await _menu.UnloadIfLoadedAsync(cancellationToken);
            await _gameplay.LoadAsync(cancellationToken);
        }

        private async UniTask ConnectAsync(string address, ushort port, CancellationToken cancellationToken)
        {
            Transport transport = Network.TransportManager.Transport;

            if (_connections.TryStartClient(transport, address, port) == false)
            {
                await EndAsync(new SessionEnd(SessionEndReason.LocalConnectionFailed), cancellationToken);

                return;
            }

            if (await _connections.WaitForClientStartAsync(transport, cancellationToken) == false)
            {
                await EndAsync(_endNotice.TakeOr(SessionEndReason.NoAnswer), cancellationToken);

                return;
            }

            if (await _connections.WaitForAuthenticationAsync(Network, JOIN_ANSWER_TIMEOUT_SECONDS, cancellationToken) == false)
            {
                await EndAsync(_endNotice.TakeOr(SessionEndReason.NoAnswer), cancellationToken);

                return;
            }

            _phase = SessionPhase.Playing;
        }

        private async UniTask EndAsync(SessionEnd end, CancellationToken cancellationToken)
        {
            if (_phase == SessionPhase.Leaving)
                return;

            _phase = SessionPhase.Leaving;
            Debug.Log($"[Session] Ending: {end.Reason} {end.Rejection}.");
            await TellClientsTheSessionClosedAsync(cancellationToken);
            await _connections.StopAllAsync(Network, cancellationToken);
            await _gameplay.UnloadIfLoadedAsync(cancellationToken);
            _endNotice.Clear();
            LastEnd = end;
            CanReconnect = _isJoinSession;
            await ShowMenuAsync(cancellationToken);
        }

        private async UniTask<bool> TryStartServerOnFreePortAsync(ushort firstPort, CancellationToken cancellationToken)
        {
            for (int attempt = 0; attempt < HOST_PORT_ATTEMPTS; attempt++)
            {
                int port = firstPort + attempt;

                if (port > ushort.MaxValue)
                    return false;

                if (await _connections.TryStartServerAsync(Network, (ushort)port, cancellationToken))
                {
                    _serverSettings.AssignPort((ushort)port);
                    Debug.Log($"[Session] Listening on port {port}.");

                    return true;
                }

                Debug.Log($"[Session] Port {port} is busy.");
            }

            return false;
        }

        private int CountOtherPlayers()
        {
            bool isServing = Network != null && Network.IsServerStarted;

            if (isServing == false)
                return 0;

            int count = 0;

            foreach (NetworkConnection connection in Network.ServerManager.Clients.Values)
            {
                bool isOtherPlayer = connection.IsAuthenticated && connection.IsLocalClient == false;

                if (isOtherPlayer)
                    count++;
            }

            return count;
        }

        private async UniTask EndAfterStartErrorAsync(Exception exception, CancellationToken cancellationToken)
        {
            Debug.LogException(exception);
            await EndAsync(new SessionEnd(SessionEndReason.StartError), cancellationToken);
        }

        // Without a short wait the close message stays in the outgoing queue when the transport stops.
        private async UniTask TellClientsTheSessionClosedAsync(CancellationToken cancellationToken)
        {
            if (Network.IsServerStarted == false)
                return;

            Network.ServerManager.Broadcast(new SessionClosedMessage());
            TimeManager time = Network.TimeManager;
            uint closeTick = time.LocalTick + CLOSE_MESSAGE_TICKS;
            await UniTask.WaitUntil(() => time.LocalTick >= closeTick, cancellationToken: cancellationToken);
        }

        private async UniTask ShowMenuAsync(CancellationToken cancellationToken)
        {
            await _menu.LoadAsync(cancellationToken);
            _phase = SessionPhase.Menu;
        }

        private int SeedOf(string seedText)
        {
            if (_seedTexts.TryRead(seedText, out int seed))
                return seed;

            return new System.Random().Next(int.MinValue, int.MaxValue);
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            bool isStopped = args.ConnectionState == LocalConnectionState.Stopped;
            bool isUnexpectedStop = isStopped && _phase == SessionPhase.Playing && _isDedicatedServer == false;

            if (isUnexpectedStop)
                EndAsync(_endNotice.TakeOr(SessionEndReason.ConnectionLost), _lifetime.Token).Forget();
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            bool isStopped = args.ConnectionState == LocalConnectionState.Stopped;
            bool isUnexpectedStop = isStopped && _phase == SessionPhase.Playing;

            if (isUnexpectedStop == false)
                return;

            if (_isDedicatedServer)
            {
                Debug.LogError("[Session] The server stopped unexpectedly.");
                Application.Quit(1);

                return;
            }

            EndAsync(new SessionEnd(SessionEndReason.ConnectionLost), _lifetime.Token).Forget();
        }
    }
}

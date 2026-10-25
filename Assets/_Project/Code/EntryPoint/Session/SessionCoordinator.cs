using System;
using System.Threading;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Server.Net.Session;
using _Project.Code.Shared.Net.Launch;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using Cysharp.Threading.Tasks;
using FishNet.Managing;
using FishNet.Managing.Timing;
using FishNet.Transporting;
using UnityEngine;

namespace _Project.Code.EntryPoint.Session
{
    // Every role loads Gameplay before networking starts, so the session services answer the handshake.
    public sealed class SessionCoordinator : ISessionControl, IDisposable
    {
        private const float JOIN_ANSWER_TIMEOUT_SECONDS = 15f;
        private const int CLOSE_MESSAGE_TICKS = 2;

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

        public SessionEnd LastEnd { get; private set; }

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
                    await HostAsync(new HostOptions(request.SeedText, request.Port, request.MaxPlayers), cancellationToken);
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
            _endNotice.Clear();
            int seed = SeedOf(options.SeedText);
            _serverSettings.Assign(seed, options.MaxPlayers);
            Debug.Log($"[Session] Hosting on port {options.Port}, seed {seed}, up to {options.MaxPlayers} players.");

            try
            {
                await EnterGameplayAsync(cancellationToken);

                if (await _connections.TryStartServerAsync(Network, options.Port, cancellationToken) == false)
                {
                    await EndAsync(new SessionEnd(SessionEndReason.StartFailed), cancellationToken);

                    return;
                }

                await ConnectAsync(NetworkLaunchArguments.LOCAL_ADDRESS, options.Port, cancellationToken);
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
            _endNotice.Clear();
            _profile.RememberAddress(address, port);
            Debug.Log($"[Session] Joining {address}:{port}.");

            try
            {
                await EnterGameplayAsync(cancellationToken);
                await ConnectAsync(address, port, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                await EndAfterStartErrorAsync(exception, cancellationToken);
            }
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
            _serverSettings.Assign(seed, request.MaxPlayers);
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
            if (await _connections.TryConnectAsync(Network, address, port, cancellationToken) == false)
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
            await ShowMenuAsync(cancellationToken);
        }

        private async UniTask EndAfterStartErrorAsync(Exception exception, CancellationToken cancellationToken)
        {
            Debug.LogException(exception);
            await EndAsync(new SessionEnd(SessionEndReason.StartFailed), cancellationToken);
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

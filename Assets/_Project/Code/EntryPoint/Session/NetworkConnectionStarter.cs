using System;
using System.Threading;
using _Project.Code.Shared.Net.Session;
using Cysharp.Threading.Tasks;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;

namespace _Project.Code.EntryPoint.Session
{
    // A start call only queues the request; these methods wait until the transport reports the result.
    public sealed class NetworkConnectionStarter
    {
        // Room above the player limit lets extra clients reach JoinGate and hear "Server full" instead of a silent refusal.
        private const int EXTRA_TRANSPORT_SLOTS = 4;
        private const float START_TIMEOUT_SECONDS = 10f;
        private const float STOP_TIMEOUT_SECONDS = 5f;

        public async UniTask<bool> TryStartServerAsync(NetworkManager network, ushort port, CancellationToken cancellationToken)
        {
            Transport transport = network.TransportManager.Transport;
            transport.SetPort(port);
            transport.SetMaximumClients(SessionLimits.MAX_PLAYERS + EXTRA_TRANSPORT_SLOTS);

            if (network.ServerManager.StartConnection() == false)
                return false;

            await WaitUntilAsync(() => IsSettled(transport.GetConnectionState(true)), START_TIMEOUT_SECONDS, cancellationToken);

            return transport.GetConnectionState(true) == LocalConnectionState.Started;
        }

        // Tugboat ignores a failed socket bind and then throws InvalidOperationException from Connect.
        public bool TryStartClient(Transport transport, string address, ushort port)
        {
            transport.SetClientAddress(address);
            transport.SetPort(port);

            try
            {
                return transport.StartConnection(false);
            }
            catch (InvalidOperationException exception)
            {
                Debug.LogError($"[Session] The local client could not open a network socket: {exception}");

                return false;
            }
        }

        public async UniTask<bool> WaitForClientStartAsync(Transport transport, CancellationToken cancellationToken)
        {
            await WaitUntilAsync(() => IsSettled(transport.GetConnectionState(false)), START_TIMEOUT_SECONDS, cancellationToken);

            return transport.GetConnectionState(false) == LocalConnectionState.Started;
        }

        public async UniTask<bool> WaitForAuthenticationAsync(NetworkManager network, float timeoutSeconds, CancellationToken cancellationToken)
        {
            await WaitUntilAsync(() => IsAuthenticated(network) || IsClientStopped(network), timeoutSeconds, cancellationToken);

            return IsAuthenticated(network);
        }

        public async UniTask StopAllAsync(NetworkManager network, CancellationToken cancellationToken)
        {
            Transport transport = network.TransportManager.Transport;

            if (transport.GetConnectionState(true) != LocalConnectionState.Stopped)
                network.ServerManager.StopConnection(true);

            if (transport.GetConnectionState(false) != LocalConnectionState.Stopped)
                network.ClientManager.StopConnection();

            bool hasStopped = await WaitUntilAsync(() => IsFullyStopped(transport), STOP_TIMEOUT_SECONDS, cancellationToken);

            if (hasStopped == false)
                Debug.LogError("[Session] The transport did not stop in time; the next session may fail to start.");
        }

        public bool IsFullyStopped(Transport transport)
        {
            bool isServerStopped = transport.GetConnectionState(true) == LocalConnectionState.Stopped;
            bool isClientStopped = transport.GetConnectionState(false) == LocalConnectionState.Stopped;

            return isServerStopped && isClientStopped;
        }

        private bool IsAuthenticated(NetworkManager network)
        {
            return network.ClientManager.Connection != null && network.ClientManager.Connection.IsAuthenticated;
        }

        private bool IsClientStopped(NetworkManager network)
        {
            return network.TransportManager.Transport.GetConnectionState(false) == LocalConnectionState.Stopped;
        }

        private bool IsSettled(LocalConnectionState state)
        {
            return state == LocalConnectionState.Started || state == LocalConnectionState.Stopped;
        }

        private async UniTask<bool> WaitUntilAsync(Func<bool> condition, float timeoutSeconds, CancellationToken cancellationToken)
        {
            float deadline = Time.unscaledTime + timeoutSeconds;
            await UniTask.WaitUntil(() => condition() || Time.unscaledTime >= deadline, cancellationToken: cancellationToken);

            return condition();
        }
    }
}

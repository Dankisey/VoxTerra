using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.Net.Session;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Server.Net.Session
{
    public sealed class JoinGate : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly ConnectedPlayers _players;
        private readonly JoinJudge _judge;
        private readonly ServerSessionSettings _settings;
        private readonly CombatCatalog _catalog;
        private readonly CombatContentHandshake _contentHandshake;
        private readonly ReplicatedComponentCatalog _replication;
        private readonly BuildVersionReader _buildVersions;
        private readonly ProcessKey _processKey;

        private JoinAuthenticator _authenticator;
        private string _buildVersion;
        private ulong _contentHash;

        public JoinGate(
            NetworkManager network,
            ConnectedPlayers players,
            JoinJudge judge,
            ServerSessionSettings settings,
            CombatCatalog catalog,
            CombatContentHandshake contentHandshake,
            ReplicatedComponentCatalog replication,
            BuildVersionReader buildVersions,
            ProcessKey processKey
        )
        {
            _network = network;
            _players = players;
            _judge = judge;
            _settings = settings;
            _catalog = catalog;
            _contentHandshake = contentHandshake;
            _replication = replication;
            _buildVersions = buildVersions;
            _processKey = processKey;
        }

        public void Initialize()
        {
            _authenticator = _network.ServerManager.GetAuthenticator() as JoinAuthenticator;

            if (_authenticator == null)
                throw new InvalidOperationException("NetworkManager has no JoinAuthenticator.");

            if (_contentHandshake.TryComputeHash(_catalog, out _contentHash, out string error) == false)
                throw new InvalidOperationException("Server " + error);

            _buildVersion = _buildVersions.Read();
            _network.ServerManager.RegisterBroadcast<JoinRequestMessage>(OnJoinRequested, requireAuthentication: false);
            _network.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
        }

        public void Dispose()
        {
            _network.ServerManager.UnregisterBroadcast<JoinRequestMessage>(OnJoinRequested);
            _network.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
        }

        private void OnJoinRequested(NetworkConnection connection, JoinRequestMessage request, Channel channel)
        {
            bool isAlreadyJudged = connection.IsAuthenticated || _players.TryGet(connection.ClientId, out _);

            if (isAlreadyJudged)
                return;

            JoinRequirements requirements = CurrentRequirements();
            JoinRejection rejection = _judge.Judge(request, requirements, _players, _processKey.IsThisProcess(request.ProcessKey));

            if (rejection == JoinRejection.None)
                Accept(connection, request);
            else
                Reject(connection, rejection, request);
        }

        private JoinRequirements CurrentRequirements()
        {
            return new JoinRequirements(_buildVersion, _replication.SchemaFingerprint, _contentHash, _settings.MaxPlayers, _settings.IsOpen);
        }

        private void Accept(NetworkConnection connection, in JoinRequestMessage request)
        {
            _players.Add(new ConnectedPlayer(connection.ClientId, request.ProfileId, request.Nickname));
            Debug.Log($"[JoinGate] {request.Nickname} joined as client {connection.ClientId}.");
            _authenticator.Accept(connection);
        }

        // The message is queued before the disconnect, which FishNet delays until outgoing data is sent.
        private void Reject(NetworkConnection connection, JoinRejection rejection, in JoinRequestMessage request)
        {
            Debug.Log($"[JoinGate] Client {connection.ClientId} rejected: {rejection}. Client build {request.BuildVersion}, server build {_buildVersion}.");
            JoinRejectedMessage message = new(rejection, _buildVersion);
            _network.ServerManager.Broadcast(connection, message, requireAuthenticated: false);
            _authenticator.Reject(connection);
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
                _players.Remove(connection.ClientId);
        }
    }
}

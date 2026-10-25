using System;
using _Project.Code.Client.Meta.Profile;
using _Project.Code.Client.Meta.Session;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.Net.Session;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Net
{
    public sealed class JoinRequester : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly CombatCatalog _catalog;
        private readonly CombatContentHandshake _contentHandshake;
        private readonly CombatContentState _contentState;
        private readonly ReplicatedComponentCatalog _replication;
        private readonly BuildVersionReader _buildVersions;
        private readonly PlayerProfileStore _profile;
        private readonly SessionEndNotice _endNotice;
        private readonly ProcessKey _processKey;

        public JoinRequester(
            NetworkManager network,
            CombatCatalog catalog,
            CombatContentHandshake contentHandshake,
            CombatContentState contentState,
            ReplicatedComponentCatalog replication,
            BuildVersionReader buildVersions,
            PlayerProfileStore profile,
            SessionEndNotice endNotice,
            ProcessKey processKey
        )
        {
            _network = network;
            _catalog = catalog;
            _contentHandshake = contentHandshake;
            _contentState = contentState;
            _replication = replication;
            _buildVersions = buildVersions;
            _profile = profile;
            _endNotice = endNotice;
            _processKey = processKey;
        }

        public void Initialize()
        {
            _network.ClientManager.OnClientConnectionState += OnClientConnectionState;
            _network.ClientManager.OnAuthenticated += OnAuthenticated;
            _network.ClientManager.RegisterBroadcast<JoinRejectedMessage>(OnJoinRejected);
            _network.ClientManager.RegisterBroadcast<SessionClosedMessage>(OnSessionClosed);
        }

        public void Dispose()
        {
            _network.ClientManager.OnClientConnectionState -= OnClientConnectionState;
            _network.ClientManager.OnAuthenticated -= OnAuthenticated;
            _network.ClientManager.UnregisterBroadcast<JoinRejectedMessage>(OnJoinRejected);
            _network.ClientManager.UnregisterBroadcast<SessionClosedMessage>(OnSessionClosed);
            _contentState.Reset();
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
                SendJoinRequest();
            else if (args.ConnectionState == LocalConnectionState.Stopped)
                _contentState.Reset();
        }

        private void SendJoinRequest()
        {
            if (_contentHandshake.TryComputeHash(_catalog, out ulong contentHash, out string error) == false)
            {
                Debug.LogError("[JoinRequester] Client " + error);
                _endNotice.Record(new SessionEnd(SessionEndReason.LocalContentInvalid));
                _network.ClientManager.StopConnection();

                return;
            }

            JoinRequestMessage request = new(
                _buildVersions.Read(),
                _replication.SchemaFingerprint,
                contentHash,
                _profile.ProfileId,
                _profile.Nickname.CurrentValue
            );

            _network.ClientManager.Broadcast(request.WithProcessKey(_processKey.Value));
        }

        // A matching content hash means the local catalog equals the server's, so its aim settings are the server's too.
        private void OnAuthenticated()
        {
            _contentState.Assign(_catalog.Aim);
        }

        private void OnJoinRejected(JoinRejectedMessage message, Channel channel)
        {
            Debug.LogWarning($"[JoinRequester] Server rejected the join: {message.Reason}. Server build {message.ServerBuildVersion}, client build {_buildVersions.Read()}.");
            _endNotice.Record(new SessionEnd(SessionEndReason.Rejected, message.Reason, message.ServerBuildVersion));
        }

        private void OnSessionClosed(SessionClosedMessage message, Channel channel)
        {
            _endNotice.Record(new SessionEnd(SessionEndReason.HostClosed));
        }
    }
}

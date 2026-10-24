using System;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Messages;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Net
{
    public sealed class CombatContentReceiver : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly CombatCatalog _catalog;
        private readonly CombatContentState _state;
        private readonly CombatContentHandshake _handshake;

        public CombatContentReceiver(NetworkManager network, CombatCatalog catalog, CombatContentState state, CombatContentHandshake handshake)
        {
            _network = network;
            _catalog = catalog;
            _state = state;
            _handshake = handshake;
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<CombatContentMessage>(OnCombatContentReceived);
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<CombatContentMessage>(OnCombatContentReceived);
            _state.Reset();
        }

        private void OnCombatContentReceived(CombatContentMessage message, Channel channel)
        {
            if (_handshake.TryValidateClient(_catalog, message, out string error))
                _state.Assign(message.Aim);
            else
                Disconnect(error);
        }

        private void Disconnect(string error)
        {
            Debug.LogError(error);
            _state.Reset();
            _network.ClientManager.StopConnection();
        }
    }
}

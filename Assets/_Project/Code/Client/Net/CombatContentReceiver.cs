using System;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Net
{
    /// <summary>Принимает combat content hash до того, как клиент начнёт предсказывать боевые действия.</summary>
    public sealed class CombatContentReceiver : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly CombatCatalog _catalog;
        private readonly CombatContentState _state;

        public CombatContentReceiver(NetworkManager network, CombatCatalog catalog, CombatContentState state)
        {
            _network = network;
            _catalog = catalog;
            _state = state;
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
            if (CombatContentHandshake.TryValidateClient(_catalog, message, out string error) == false)
            {
                Debug.LogError(error);
                _state.Reset();
                _network.ClientManager.StopConnection();

                return;
            }

            _state.Assign(message.Aim);
        }
    }
}

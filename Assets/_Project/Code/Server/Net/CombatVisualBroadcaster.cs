using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Messages;
using FishNet.Broadcast;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;

namespace _Project.Code.Server.Net
{
    /// <summary>Рассылает боевую косметику игрока и моба одним надёжным каналом.</summary>
    /// <remarks>
    /// Снаряд и зона могут пережить сетевой объект источника. Общий broadcast сохраняет их
    /// появление и удаление даже после его выгрузки; мост нужен только для адреса новичка.
    /// </remarks>
    public sealed class CombatVisualBroadcaster : ICombatVisualSender
    {
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;

        public CombatVisualBroadcaster(NetworkManager network, NetworkObjectRegistry objects)
        {
            _network = network;
            _objects = objects;
        }

        public void BroadcastProjectile(ProjectileVisualMessage message)
        {
            _network.ServerManager.Broadcast(message, true, Channel.Reliable);
        }

        public void CancelProjectile(ProjectileCancelMessage message)
        {
            _network.ServerManager.Broadcast(message, true, Channel.Reliable);
        }

        public void RestProjectile(ProjectileRestMessage message)
        {
            _network.ServerManager.Broadcast(message, true, Channel.Reliable);
        }

        public void BroadcastZone(ZoneVisualMessage message)
        {
            _network.ServerManager.Broadcast(message, true, Channel.Reliable);
        }

        public void RemoveZone(ZoneRemovedMessage message)
        {
            _network.ServerManager.Broadcast(message, true, Channel.Reliable);
        }

        public bool CanSendToPlayer(uint networkId)
        {
            return TryGetConnection(networkId, out _);
        }

        public bool TrySendZoneSnapshot(uint networkId, ZoneVisualMessage message)
        {
            return TrySend(networkId, message);
        }

        public bool TrySendProjectileRestSnapshot(uint networkId, ProjectileRestMessage message)
        {
            return TrySend(networkId, message);
        }

        private bool TrySend<TMessage>(uint networkId, TMessage message) where TMessage : struct, IBroadcast
        {
            if (TryGetConnection(networkId, out NetworkConnection connection) == false)
                return false;

            _network.ServerManager.Broadcast(connection, message, true, Channel.Reliable);

            return true;
        }

        private bool TryGetConnection(uint networkId, out NetworkConnection connection)
        {
            connection = null;

            if (_objects.TryGetBridge(networkId, out PlayerNetworkBridge bridge) == false)
                return false;

            NetworkConnection owner = bridge.Owner;
            bool isReady = bridge.IsServerStarted && owner != null && owner.IsValid && owner.IsAuthenticated;

            if (isReady == false)
                return false;

            connection = owner;

            return true;
        }
    }
}

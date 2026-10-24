using _Project.Code.Shared.Net.Replication;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class NetworkPlayerEntity : IPlayerEntitySource
    {
        private const uint NO_NETWORK_ID = 0u;

        private readonly EntityReplicator _replicator;
        private readonly GameContext _game;

        public NetworkPlayerEntity(EntityReplicator replicator, GameContext game)
        {
            _replicator = replicator;
            _game = game;
        }

        public GameEntity Entity
        {
            get
            {
                uint networkId = _replicator != null ? _replicator.NetworkId : NO_NETWORK_ID;

                return networkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(networkId);
            }
        }
    }
}

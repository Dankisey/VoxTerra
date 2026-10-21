using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Streaming;
using Entitas;
using FishNet.Managing;
using Unity.Mathematics;

namespace _Project.Code.Server.World
{

    public sealed class PlayerResidencySource : IChunkResidencySource
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _players;
        private readonly NetworkManager _network;

        public PlayerResidencySource(Contexts contexts, WorldSettings settings, NetworkManager network)
        {
            _network = network;
            _players = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.Position));
            RadiusChunks = settings.SimulationRadiusChunks;
        }

        public int RadiusChunks { get; }
        public bool RequiresMesh => false;
        public bool RequiresPathGraph => _network.IsServerStarted;

        public void CollectCenters(List<float3> destination)
        {
            foreach (GameEntity player in _players.GetEntities(_buffer))
                destination.Add(player.position.Value);
        }
    }
}

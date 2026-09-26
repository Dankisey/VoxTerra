using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Streaming;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Server.World
{
    /// <summary>Вокруг каждого игрока мир прогружен, иначе столкновения не по чему считать.</summary>
    /// <remarks>
    /// Отказ от мешей выражен флагом, а не <c>UNITY_SERVER</c>: хосту меши нужны, их просит
    /// клиентский центр. Радиус строго меньше визуального.
    /// </remarks>
    public sealed class PlayerResidencySource : IChunkResidencySource
    {
        private const int INITIAL_BUFFER_CAPACITY = 16;

        private readonly List<GameEntity> _buffer = new(INITIAL_BUFFER_CAPACITY);
        private readonly IGroup<GameEntity> _players;

        public PlayerResidencySource(Contexts contexts, WorldSettings settings)
        {
            _players = contexts.game.GetGroup(GameMatcher.AllOf(GameMatcher.Player, GameMatcher.Position));
            RadiusChunks = settings.SimulationRadiusChunks;
        }

        public int RadiusChunks { get; }
        public bool RequiresMesh => false;

        public void CollectCenters(List<float3> destination)
        {
            foreach (GameEntity player in _players.GetEntities(_buffer))
                destination.Add(player.position.Value);
        }
    }
}

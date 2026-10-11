using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <remarks>
    /// Радиус у каждого центра свой: серверу нужны данные столкновений в маленьком радиусе, клиенту — картинка
    /// в большом. У выделенного сервера <see cref="RequiresMesh"/> не выставлен, и меширования нет вовсе.
    /// </remarks>
    public readonly struct ResidencyCenter
    {
        public readonly int3 ChunkCoordinate;
        public readonly int RadiusChunks;
        public readonly bool RequiresMesh;
        public readonly bool RequiresPathGraph;

        public ResidencyCenter(int3 chunkCoordinate, int radiusChunks, bool requiresMesh)
            : this(chunkCoordinate, radiusChunks, requiresMesh, false)
        {
        }

        private ResidencyCenter(int3 chunkCoordinate, int radiusChunks, bool requiresMesh, bool requiresPathGraph)
        {
            ChunkCoordinate = chunkCoordinate;
            RadiusChunks = radiusChunks;
            RequiresMesh = requiresMesh;
            RequiresPathGraph = requiresPathGraph;
        }

        public ResidencyCenter WithPathGraph(bool requiresPathGraph)
        {
            return new ResidencyCenter(ChunkCoordinate, RadiusChunks, RequiresMesh, requiresPathGraph);
        }
    }
}

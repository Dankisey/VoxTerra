using Unity.Mathematics;

namespace _Project.Code.Shared.World.Streaming
{
    /// <summary>
    /// Точка, вокруг которой мир обязан быть прогружен, со своим радиусом.
    /// </summary>
    /// <remarks>
    /// Радиус у каждого центра свой, потому что источники разные: серверу нужны данные
    /// для столкновений в маленьком радиусе вокруг игроков, клиенту — картинка в большом
    /// радиусе вокруг камеры. На хосте оба центра действуют одновременно, и множество
    /// нужных чанков получается их объединением, а не двумя отдельными мирами.
    ///
    /// Флаг <see cref="RequiresMesh"/> отделяет «нужны данные» от «нужна картинка»:
    /// у выделенного сервера он не выставлен ни у одного центра, и конвейер не тратит
    /// ни одного задания на меширование.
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

        /// <summary>Тот же центр, вокруг которого нужен ещё и граф связности.</summary>
        public ResidencyCenter WithPathGraph(bool requiresPathGraph)
        {
            return new ResidencyCenter(ChunkCoordinate, RadiusChunks, RequiresMesh, requiresPathGraph);
        }
    }
}

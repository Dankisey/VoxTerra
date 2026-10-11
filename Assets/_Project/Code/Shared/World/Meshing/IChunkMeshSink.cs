using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{
    /// <remarks>
    /// Массивы принадлежат вызывающему и переиспользуются на следующем чанке: приёмник
    /// обязан скопировать из них всё, что ему нужно, прямо в вызове.
    /// </remarks>
    public interface IChunkMeshSink
    {
        void Submit(
            int3 chunkCoordinate,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices
        );

        void Hide(int3 chunkCoordinate);
    }
}

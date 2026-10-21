using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{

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

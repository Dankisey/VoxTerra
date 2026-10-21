using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{

    public sealed class NullChunkMeshSink : IChunkMeshSink
    {
        public void Submit(
            int3 chunkCoordinate,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices
        )
        {
        }

        public void Hide(int3 chunkCoordinate)
        {
        }
    }
}

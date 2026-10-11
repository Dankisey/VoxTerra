using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>Приёмник геометрии для выделенного сервера: считать мир нужно, показывать — некому.</summary>
    /// <remarks>
    /// Серверные центры мешей не просят, и до заглушки дело не доходит: она нужна, чтобы конвейеру
    /// без ветвлений всегда было кому отдать результат.
    /// </remarks>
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

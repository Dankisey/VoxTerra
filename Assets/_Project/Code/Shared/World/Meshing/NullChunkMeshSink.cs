using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>
    /// Приёмник геометрии для выделенного сервера: считать мир нужно, показывать — некому.
    /// </summary>
    /// <remarks>
    /// В headless-билде нет ни материалов, ни рендерера, а воксельные данные серверу нужны
    /// для столкновений. Заглушка позволяет конвейеру работать одинаково в обоих билдах,
    /// не обрастая ветвлениями.
    /// </remarks>
    public sealed class NullChunkMeshSink : IChunkMeshSink
    {
        public void Submit(int3 chunkCoordinate, NativeArray<ChunkVertex> vertices, NativeArray<int> indices)
        {
        }
    }
}

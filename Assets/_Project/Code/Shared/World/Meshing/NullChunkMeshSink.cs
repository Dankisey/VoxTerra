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
    ///
    /// Заданий меширования при этом не ставится вовсе: серверные центры резидентности
    /// объявляют, что меши им не нужны, и до заглушки дело не доходит. Она существует
    /// ради того, чтобы конвейеру всегда было кому отдать результат.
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

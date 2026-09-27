using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>
    /// Приёмник готовой геометрии чанка.
    /// </summary>
    /// <remarks>
    /// Граница между «посчитали геометрию» и «показали её». Конвейер чанков живёт
    /// в <c>Shared</c>, а <c>UnityEngine.Mesh</c>, материалы и пул объектов — в <c>Client</c>,
    /// и <c>Shared</c> клиента не видит: это проверяет компилятор через asmdef.
    /// Интерфейс — единственный способ отдать результат наружу, не нарушив инвариант 6.
    ///
    /// Массивы принадлежат вызывающему и переиспользуются на следующем чанке: приёмник
    /// обязан скопировать из них всё, что ему нужно, прямо в вызове.
    ///
    /// Индексы приезжают двумя наборами поверх общего вершинного буфера: непрозрачная
    /// геометрия и вода. Вода рисуется отдельным сабмешем с прозрачным материалом.
    /// </remarks>
    public interface IChunkMeshSink
    {
        void Submit(
            int3 chunkCoordinate,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices
        );

        /// <summary>Убирает отображение чанка: он выгружен или перестал нуждаться в меше.</summary>
        void Hide(int3 chunkCoordinate);
    }
}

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
    /// </remarks>
    public interface IChunkMeshSink
    {
        void Submit(int3 chunkCoordinate, NativeArray<ChunkVertex> vertices, NativeArray<int> indices);
    }
}

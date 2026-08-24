using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.World
{
    /// <summary>
    /// Переносит посчитанные вершины и индексы в <see cref="Mesh"/>.
    /// </summary>
    /// <remarks>
    /// Запись идёт через <c>Mesh.MeshData</c>, то есть прямо в вершинный буфер, без
    /// промежуточных managed-массивов: раскладка <see cref="ChunkVertex"/> уже совпадает
    /// с описанием буфера.
    ///
    /// Сабмешей всегда два — непрозрачная геометрия и вода, — даже когда воды в чанке нет.
    /// Пустой сабмеш Unity пропускает при отрисовке, а постоянное число сабмешей означает
    /// постоянное число материалов у рендерера, то есть ни одной перенастройки при выдаче
    /// объекта из пула.
    ///
    /// Границы меша ставятся вручную, а пересчёт выключен флагом. Это не микрооптимизация:
    /// пересчёт границ по двадцати тысячам вершин идёт на главном потоке и заметен на каждом
    /// чанке, а границы чанка известны заранее и всегда одни и те же — куб со стороной чанка.
    ///
    /// Индексы 32-битные: чанк 32³ легко переваливает за 65 535 вершин, и на 16 битах
    /// геометрия начала бы рваться на сложном рельефе.
    /// </remarks>
    public static class ChunkMeshBuilder
    {
        /// <summary>Сабмеш непрозрачной геометрии.</summary>
        public const int OPAQUE_SUBMESH = 0;

        /// <summary>Сабмеш воды: прозрачный материал, своя очередь рендера.</summary>
        public const int WATER_SUBMESH = 1;

        private const int SUBMESH_COUNT = 2;

        private static readonly VertexAttributeDescriptor[] VertexLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)
        };

        private static readonly Bounds ChunkBounds = new Bounds(
            Vector3.one * (WorldConstants.CHUNK_SIZE * 0.5f),
            Vector3.one * WorldConstants.CHUNK_SIZE);

        public static void Apply(
            Mesh mesh,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices)
        {
            Mesh.MeshDataArray meshDataArray = Mesh.AllocateWritableMeshData(1);
            Mesh.MeshData meshData = meshDataArray[0];

            meshData.SetVertexBufferParams(vertices.Length, VertexLayout);
            meshData.SetIndexBufferParams(indices.Length + waterIndices.Length, IndexFormat.UInt32);
            meshData.GetVertexData<ChunkVertex>().CopyFrom(vertices);

            NativeArray<int> indexBuffer = meshData.GetIndexData<int>();
            CopyInto(indexBuffer, indices, 0);
            CopyInto(indexBuffer, waterIndices, indices.Length);

            meshData.subMeshCount = SUBMESH_COUNT;
            meshData.SetSubMesh(
                OPAQUE_SUBMESH,
                new SubMeshDescriptor(0, indices.Length),
                MeshUpdateFlags.DontRecalculateBounds);
            meshData.SetSubMesh(
                WATER_SUBMESH,
                new SubMeshDescriptor(indices.Length, waterIndices.Length),
                MeshUpdateFlags.DontRecalculateBounds);

            Mesh.ApplyAndDisposeWritableMeshData(meshDataArray, mesh, MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = ChunkBounds;
        }

        /// <summary>
        /// Копирует набор индексов в общий буфер начиная с заданного смещения.
        /// </summary>
        /// <remarks>
        /// Пустой набор пропускается, и это не перестраховка. Проверка аргументов
        /// в <c>NativeArray.Copy</c> считает <c>dstIndex</c>, равный длине приёмника,
        /// выходом за границы даже при нулевой длине копирования, — а ровно так и выглядит
        /// чанк без воды: непрозрачные индексы заняли буфер целиком, воде остаётся ноль.
        /// Такой чанк в мире — подавляющее большинство, и без этой проверки конвейер падает
        /// на первом же из них.
        /// </remarks>
        private static void CopyInto(NativeArray<int> destination, NativeArray<int> source, int offset)
        {
            if (source.Length == 0)
                return;

            NativeArray<int>.Copy(source, 0, destination, offset, source.Length);
        }
    }
}

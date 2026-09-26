using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Meshing;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.World
{
    /// <remarks>
    /// Сабмешей всегда два, даже без воды: постоянное число материалов не требует перенастройки
    /// рендерера при выдаче из пула. Границы задаются вручную — пересчёт по двадцати тысячам
    /// вершин заметен на главном потоке. Индексы 32-битные: чанк легко переваливает за 65 535 вершин.
    /// </remarks>
    public static class ChunkMeshBuilder
    {
        public const int OPAQUE_SUBMESH = 0;
        public const int WATER_SUBMESH = 1;

        private const int SUBMESH_COUNT = 2;
        private const int MESH_COUNT = 1;

        private static readonly VertexAttributeDescriptor[] VertexLayout =
        {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)
        };

        private static readonly Bounds ChunkBounds = new(
            Vector3.one * (WorldConstants.CHUNK_SIZE * 0.5f),
            Vector3.one * WorldConstants.CHUNK_SIZE
        );

        public static void Apply(
            Mesh mesh,
            NativeArray<ChunkVertex> vertices,
            NativeArray<int> indices,
            NativeArray<int> waterIndices
        )
        {
            Mesh.MeshDataArray meshDataArray = Mesh.AllocateWritableMeshData(MESH_COUNT);
            Mesh.MeshData meshData = meshDataArray[0];
            int indexCount = indices.Length + waterIndices.Length;

            meshData.SetVertexBufferParams(vertices.Length, VertexLayout);
            meshData.SetIndexBufferParams(indexCount, IndexFormat.UInt32);
            meshData.GetVertexData<ChunkVertex>().CopyFrom(vertices);

            NativeArray<int> indexBuffer = meshData.GetIndexData<int>();
            CopyInto(indexBuffer, indices, 0);
            CopyInto(indexBuffer, waterIndices, indices.Length);

            SubMeshDescriptor opaque = new(0, indices.Length);
            SubMeshDescriptor water = new(indices.Length, waterIndices.Length);

            meshData.subMeshCount = SUBMESH_COUNT;
            meshData.SetSubMesh(OPAQUE_SUBMESH, opaque, MeshUpdateFlags.DontRecalculateBounds);
            meshData.SetSubMesh(WATER_SUBMESH, water, MeshUpdateFlags.DontRecalculateBounds);

            Mesh.ApplyAndDisposeWritableMeshData(meshDataArray, mesh, MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = ChunkBounds;
        }

        /// <remarks>
        /// Пустой набор пропускается: <c>NativeArray.Copy</c> считает смещение, равное длине
        /// приёмника, выходом за границы даже при нулевой длине — а так выглядит любой чанк без воды.
        /// </remarks>
        private static void CopyInto(NativeArray<int> destination, NativeArray<int> source, int offset)
        {
            if (source.Length > 0)
                NativeArray<int>.Copy(source, 0, destination, offset, source.Length);
        }
    }
}

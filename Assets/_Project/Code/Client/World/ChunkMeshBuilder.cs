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
    /// Границы меша ставятся вручную, а пересчёт выключен флагом. Это не микрооптимизация:
    /// пересчёт границ по двадцати тысячам вершин идёт на главном потоке и заметен на каждом
    /// чанке, а границы чанка известны заранее и всегда одни и те же — куб со стороной чанка.
    ///
    /// Индексы 32-битные: чанк 32³ легко переваливает за 65 535 вершин, и на 16 битах
    /// геометрия начала бы рваться на сложном рельефе.
    /// </remarks>
    public static class ChunkMeshBuilder
    {
        private static readonly VertexAttributeDescriptor[] VertexLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4)
        };

        private static readonly Bounds ChunkBounds = new Bounds(
            Vector3.one * (WorldConstants.CHUNK_SIZE * 0.5f),
            Vector3.one * WorldConstants.CHUNK_SIZE);

        public static void Apply(Mesh mesh, NativeArray<ChunkVertex> vertices, NativeArray<int> indices)
        {
            Mesh.MeshDataArray meshDataArray = Mesh.AllocateWritableMeshData(1);
            Mesh.MeshData meshData = meshDataArray[0];

            meshData.SetVertexBufferParams(vertices.Length, VertexLayout);
            meshData.SetIndexBufferParams(indices.Length, IndexFormat.UInt32);
            meshData.GetVertexData<ChunkVertex>().CopyFrom(vertices);
            meshData.GetIndexData<int>().CopyFrom(indices);

            meshData.subMeshCount = 1;
            meshData.SetSubMesh(
                0,
                new SubMeshDescriptor(0, indices.Length),
                MeshUpdateFlags.DontRecalculateBounds);

            Mesh.ApplyAndDisposeWritableMeshData(meshDataArray, mesh, MeshUpdateFlags.DontRecalculateBounds);
            mesh.bounds = ChunkBounds;
        }
    }
}

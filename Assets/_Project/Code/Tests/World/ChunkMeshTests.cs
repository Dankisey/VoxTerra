using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Meshing;
using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.World
{
    /// <summary>
    /// Мешер чанка: отбрасывание граней, границы чанка, затенение углов и выбор диагонали.
    /// </summary>
    /// <remarks>
    /// Всё, что здесь проверяется, глазами ловится плохо: дыра в стене на границе чанков
    /// выглядит как «где-то мелькнуло», а неверная диагональ — как «странный шов», и обе
    /// причины ищутся потом неделю. Мешер поэтому и живёт в <c>Shared</c>: тестовая сборка
    /// видит только её.
    /// </remarks>
    [TestFixture]
    public sealed class ChunkMeshTests
    {
        private const int SLOT_CAPACITY = 16;
        private const int VERTICES_PER_FACE = 4;
        private const int INDICES_PER_FACE = 6;

        private static readonly int3 TestChunk = int3.zero;
        private static readonly float3 Up = new float3(0f, 1f, 0f);

        private ChunkStore _store;
        private BlockPropertyTables _blockProperties;
        private NativeList<ChunkVertex> _vertices;
        private NativeList<int> _indices;
        private NativeList<int> _waterIndices;

        [SetUp]
        public void SetUp()
        {
            _store = new ChunkStore(SLOT_CAPACITY);
            _blockProperties = new BlockPropertyTables();
            _vertices = new NativeList<ChunkVertex>(Allocator.Persistent);
            _indices = new NativeList<int>(Allocator.Persistent);
            _waterIndices = new NativeList<int>(Allocator.Persistent);
        }

        [TearDown]
        public void TearDown()
        {
            _vertices.Dispose();
            _indices.Dispose();
            _waterIndices.Dispose();
            _blockProperties.Dispose();
            _store.Dispose();
        }

        [Test]
        public void SingleBlock_EmitsSixFaces()
        {
            StoreBlocks(new Dictionary<int3, BlockType> { { new int3(5, 5, 5), BlockType.Stone } });

            Mesh();

            Assert.That(FaceCount, Is.EqualTo(6));
            Assert.That(_vertices.Length, Is.EqualTo(6 * VERTICES_PER_FACE));
            Assert.That(_indices.Length, Is.EqualTo(6 * INDICES_PER_FACE));
        }

        [Test]
        public void TwoAdjacentBlocks_HideTheFacesTheyShare()
        {
            StoreBlocks(new Dictionary<int3, BlockType>
            {
                { new int3(5, 5, 5), BlockType.Stone },
                { new int3(6, 5, 5), BlockType.Stone }
            });

            Mesh();

            Assert.That(FaceCount, Is.EqualTo(10));
        }

        [Test]
        public void SolidChunk_SurroundedBySolidChunks_EmitsNothing()
        {
            ChunkTestFactory.StoreUniform(_store, TestChunk, BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(1, 0, 0), BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(-1, 0, 0), BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 1, 0), BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(0, -1, 0), BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 0, 1), BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 0, -1), BlockType.Stone);

            Mesh();

            Assert.That(_vertices.Length, Is.EqualTo(0));
        }

        [Test]
        public void SolidChunk_WithoutResidentNeighbours_EmitsNothing()
        {
            ChunkTestFactory.StoreUniform(_store, TestChunk, BlockType.Stone);

            Mesh();

            Assert.That(_vertices.Length, Is.EqualTo(0));
        }

        [Test]
        public void SolidChunk_UnderAirChunk_EmitsOneTopFacePerColumn()
        {
            ChunkTestFactory.StoreUniform(_store, TestChunk, BlockType.Stone);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 1, 0), BlockType.Air);

            Mesh();

            Assert.That(FaceCount, Is.EqualTo(WorldConstants.CHUNK_SIZE_SQUARED));
        }

        [Test]
        public void EveryVertex_KeepsAlphaAtZero()
        {
            StoreBlocks(new Dictionary<int3, BlockType> { { new int3(5, 5, 5), BlockType.Stone } });

            Mesh();

            for (int vertex = 0; vertex < _vertices.Length; vertex++)
                Assert.That(_vertices[vertex].Color.a, Is.EqualTo(0), "Вершина " + vertex);
        }

        [Test]
        public void CornerWithTwoOccludingNeighbours_IsDarkest()
        {
            const float DARKEST_MULTIPLIER = 0.40f;

            // Три блока вокруг одного угла верхней грани: два боковых и угловой.
            StoreBlocks(new Dictionary<int3, BlockType>
            {
                { new int3(5, 5, 5), BlockType.Stone },
                { new int3(6, 6, 5), BlockType.Stone },
                { new int3(5, 6, 6), BlockType.Stone },
                { new int3(6, 6, 6), BlockType.Stone }
            });

            Mesh();

            Color32 stone = BlockProperties.Colors[(int)BlockType.Stone];

            Assert.That(ColorOf(new float3(6f, 6f, 6f), Up).r, Is.EqualTo((byte)(stone.r * DARKEST_MULTIPLIER)));
            Assert.That(ColorOf(new float3(5f, 6f, 5f), Up).r, Is.EqualTo(stone.r));
        }

        [Test]
        public void QuadDiagonal_IsNotFlippedWhenOcclusionIsEven()
        {
            StoreBlocks(new Dictionary<int3, BlockType> { { new int3(5, 5, 5), BlockType.Stone } });

            Mesh();

            int firstVertex = IndexOfVertex(new float3(5f, 6f, 5f), Up);

            Assert.That(FirstIndexOfFaceAt(firstVertex), Is.EqualTo(firstVertex));
        }

        [Test]
        public void QuadDiagonal_IsFlippedWhenOppositeCornersAreBrighter()
        {
            // Затемнены только два противоположных угла грани: ровно тот случай,
            // ради которого диагональ и выбирается.
            StoreBlocks(new Dictionary<int3, BlockType>
            {
                { new int3(5, 5, 5), BlockType.Stone },
                { new int3(4, 6, 6), BlockType.Stone },
                { new int3(6, 6, 4), BlockType.Stone }
            });

            Mesh();

            int firstVertex = IndexOfVertex(new float3(5f, 6f, 5f), Up);

            Assert.That(FirstIndexOfFaceAt(firstVertex), Is.EqualTo(firstVertex + 1));
        }

        [Test]
        public void Water_EmitsEveryFaceButTheBottomOne()
        {
            StoreBlocks(new Dictionary<int3, BlockType> { { new int3(5, 5, 5), BlockType.Water } });

            Mesh();

            Assert.That(FaceCount, Is.EqualTo(ChunkFaces.DIRECTION_COUNT - 1));
            Assert.That(_waterIndices.Length, Is.EqualTo((ChunkFaces.DIRECTION_COUNT - 1) * INDICES_PER_FACE));
            Assert.That(_indices.Length, Is.EqualTo(0));
        }

        [Test]
        public void WaterOnWater_HasNoFaceBetweenThem()
        {
            StoreBlocks(new Dictionary<int3, BlockType>
            {
                { new int3(5, 5, 5), BlockType.Water },
                { new int3(5, 6, 5), BlockType.Water }
            });

            Mesh();

            // Четыре бока у нижнего блока и пять граней у верхнего: общей границы между ними нет.
            Assert.That(FaceCount, Is.EqualTo(9));
        }

        [Test]
        public void Updraft_IsNeverDrawn_AndWaterBesideItKeepsItsFace()
        {
            StoreBlocks(new Dictionary<int3, BlockType>
            {
                { new int3(5, 5, 5), BlockType.Updraft },
                { new int3(5, 6, 5), BlockType.Updraft },
                { new int3(6, 5, 5), BlockType.Water }
            });

            Mesh();

            // Пять граней воды, как у одиночного блока: поток для глаза — воздух.
            Assert.That(FaceCount, Is.EqualTo(ChunkFaces.DIRECTION_COUNT - 1));
            Assert.That(_indices.Length, Is.EqualTo(0));
        }

        [Test]
        public void SandUnderWater_KeepsItsTopFace()
        {
            StoreBlocks(new Dictionary<int3, BlockType>
            {
                { new int3(5, 5, 5), BlockType.Sand },
                { new int3(5, 6, 5), BlockType.Water }
            });

            Mesh();

            // Дно видно сквозь воду: правило отбрасывания смотрит на непрозрачность соседа,
            // а вода непрозрачной не является.
            Assert.That(_indices.Length, Is.EqualTo(ChunkFaces.DIRECTION_COUNT * INDICES_PER_FACE));
            Assert.That(ColorOf(new float3(5f, 6f, 5f), Up), Is.EqualTo(BlockProperties.Colors[(int)BlockType.Sand]));
        }

        [Test]
        public void DiagonalNeighbourChunk_DarkensTheCornerItTouches()
        {
            const float DIM_MULTIPLIER = 0.75f;

            // Блок стоит в углу чанка, поэтому угол его верхней грани щупает сразу три
            // соседних чанка: два граневых и один диагональный.
            int3 cornerBlock = new int3(0, 5, 0);
            float3 cornerVertex = new float3(0f, 6f, 0f);

            StoreBlocks(new Dictionary<int3, BlockType> { { cornerBlock, BlockType.Stone } });
            StoreFaceNeighbours(BlockType.Air);

            Mesh();

            Color32 stone = BlockProperties.Colors[(int)BlockType.Stone];

            // Диагонального чанка нет, он отвечает камнем — и угол зря затенён.
            Assert.That(ColorOf(cornerVertex, Up).r, Is.EqualTo((byte)(stone.r * DIM_MULTIPLIER)));

            ChunkTestFactory.StoreUniform(_store, new int3(-1, 0, -1), BlockType.Air);
            Mesh();

            Assert.That(ColorOf(cornerVertex, Up).r, Is.EqualTo(stone.r));
        }

        private int FaceCount => _vertices.Length / VERTICES_PER_FACE;

        private void StoreBlocks(Dictionary<int3, BlockType> blocksByWorldPosition)
        {
            ChunkTestFactory.StoreWithBlocks(_store, TestChunk, BlockType.Air, blocksByWorldPosition);
        }

        /// <summary>Кладёт вокруг тестового чанка шесть граневых соседей, залитых одним типом.</summary>
        private void StoreFaceNeighbours(BlockType fill)
        {
            ChunkTestFactory.StoreUniform(_store, new int3(1, 0, 0), fill);
            ChunkTestFactory.StoreUniform(_store, new int3(-1, 0, 0), fill);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 1, 0), fill);
            ChunkTestFactory.StoreUniform(_store, new int3(0, -1, 0), fill);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 0, 1), fill);
            ChunkTestFactory.StoreUniform(_store, new int3(0, 0, -1), fill);
        }

        private void Mesh()
        {
            _vertices.Clear();
            _indices.Clear();
            _waterIndices.Clear();

            ChunkMeshJob job = new ChunkMeshJob
            {
                ChunkCoordinate = TestChunk,
                World = _store.CreateView(),
                IsOpaque = _blockProperties.IsOpaque,
                BlockColors = _blockProperties.Colors,
                Vertices = _vertices,
                Indices = _indices,
                WaterIndices = _waterIndices
            };

            job.Run();
        }

        private Color32 ColorOf(float3 position, float3 normal)
        {
            return _vertices[IndexOfVertex(position, normal)].Color;
        }

        private int IndexOfVertex(float3 position, float3 normal)
        {
            for (int vertexIndex = 0; vertexIndex < _vertices.Length; vertexIndex++)
            {
                ChunkVertex vertex = _vertices[vertexIndex];

                if (math.all(vertex.Position == position) && math.all(vertex.Normal == normal))
                    return vertexIndex;
            }

            Assert.Fail("Вершины с такой позицией и нормалью в меше нет.");

            return -1;
        }

        /// <summary>
        /// Первый индекс треугольников грани, которой принадлежит вершина.
        /// </summary>
        /// <remarks>
        /// Каждая грань добавляет ровно четыре вершины и шесть индексов, поэтому номер грани
        /// однозначно считается из номера вершины.
        /// </remarks>
        private int FirstIndexOfFaceAt(int firstVertexOfFace)
        {
            int faceIndex = firstVertexOfFace / VERTICES_PER_FACE;

            return _indices[faceIndex * INDICES_PER_FACE];
        }
    }
}

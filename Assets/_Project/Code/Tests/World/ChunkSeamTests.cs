using System;
using System.Collections.Generic;
using System.Globalization;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Meshing;
using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.World
{
    [TestFixture]
    public sealed class ChunkSeamTests
    {
        private const int SLOT_CAPACITY = 64;
        private const int PATCH_RADIUS = 3;
        private const int PATCH_BOTTOM = -3;
        private const int WATER_DEPTH = 2;
        private const int MAX_SHORE_HEIGHT = 2;
        private const int SHORE_STEP = 1;
        private const int INDICES_PER_TRIANGLE = 3;
        private const int INSIDE_CHUNK_Z = WorldConstants.CHUNK_SIZE / 2;
        private const int CORNER_COORDINATE = WorldConstants.CHUNK_SIZE - 1;
        private readonly ChunkTestFactory _chunkTestFactory;
        private readonly BlockProperties _blockProperties;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ChunkSeamTests()
        {
            _blockProperties = _testComposition.Get<BlockProperties>();
            _chunkTestFactory = _testComposition.Get<ChunkTestFactory>();
        }

        [TestCase(SurfaceShape.FlatLand, 0)]
        [TestCase(SurfaceShape.FlatLand, -WorldConstants.CHUNK_SIZE)]
        [TestCase(SurfaceShape.FlatWater, 0)]
        [TestCase(SurfaceShape.FlatWater, -WorldConstants.CHUNK_SIZE)]
        [TestCase(SurfaceShape.SteppedShore, 0)]
        [TestCase(SurfaceShape.SteppedShore, -WorldConstants.CHUNK_SIZE)]
        public void ResidentChunkSeam_KeepsGeometryNormalsColorsAndTriangles(SurfaceShape shape, int seamZ)
        {
            int3 seamOrigin = new int3(CORNER_COORDINATE, CORNER_COORDINATE, seamZ);
            int3 insideOrigin = new int3(CORNER_COORDINATE, CORNER_COORDINATE, INSIDE_CHUNK_Z);
            MeshTriangles seam = MeshAt(shape, seamOrigin);
            MeshTriangles inside = MeshAt(shape, insideOrigin);

            Assert.That(inside.OpaqueTriangles, Is.Not.Empty, "Reference area must contain land or a lake bed.");

            if (shape == SurfaceShape.FlatLand)
                Assert.That(inside.WaterTriangles, Is.Empty);
            else
                Assert.That(inside.WaterTriangles, Is.Not.Empty, "Reference area must contain a water surface.");

            Assert.That(seam.OpaqueTriangles, Is.EqualTo(inside.OpaqueTriangles), "Opaque mesh changed at a chunk seam.");
            Assert.That(seam.WaterTriangles, Is.EqualTo(inside.WaterTriangles), "Water mesh changed at a chunk seam.");
        }

        private MeshTriangles MeshAt(SurfaceShape shape, int3 patchOrigin)
        {
            Dictionary<int3, BlockType> blocks = BuildBlocks(shape, patchOrigin);
            Dictionary<int3, Dictionary<int3, BlockType>> chunks = GroupBlocks(blocks);
            MeshTriangles triangles = new MeshTriangles();

            using (ChunkStore store = new ChunkStore(SLOT_CAPACITY))
            using (BlockPropertyTables properties = new BlockPropertyTables(properties: _blockProperties))
            using (NativeList<ChunkVertex> vertices = new NativeList<ChunkVertex>(Allocator.Persistent))
            using (NativeList<int> indices = new NativeList<int>(Allocator.Persistent))
            using (NativeList<int> waterIndices = new NativeList<int>(Allocator.Persistent))
            {
                StoreChunks(store, chunks);
                ChunkStoreView world = store.CreateView();
                AssertStoredBlocks(world, blocks);

                foreach (int3 chunk in chunks.Keys)
                {
                    AssertResidentNeighbours(store, chunk);
                    vertices.Clear();
                    indices.Clear();
                    waterIndices.Clear();

                    ChunkMeshJob job = new ChunkMeshJob
                    {
                        ChunkCoordinate = chunk,
                        World = world,
                        IsOpaque = properties.IsOpaque,
                        BlockColors = properties.Colors,
                        Vertices = vertices,
                        Indices = indices,
                        WaterIndices = waterIndices
                    };

                    job.Run();

                    int3 chunkOrigin = default(ChunkCoordinates).ToWorldOrigin(chunk);
                    AddTriangles(triangles.OpaqueTriangles, vertices, indices, chunkOrigin, patchOrigin);
                    AddTriangles(triangles.WaterTriangles, vertices, waterIndices, chunkOrigin, patchOrigin);
                }
            }

            triangles.OpaqueTriangles.Sort(StringComparer.Ordinal);
            triangles.WaterTriangles.Sort(StringComparer.Ordinal);

            return triangles;
        }

        private Dictionary<int3, BlockType> BuildBlocks(SurfaceShape shape, int3 patchOrigin)
        {
            Dictionary<int3, BlockType> blocks = new Dictionary<int3, BlockType>();

            for (int z = -PATCH_RADIUS; z <= PATCH_RADIUS; z++)
            {
                for (int x = -PATCH_RADIUS; x <= PATCH_RADIUS; x++)
                {
                    int surface = SurfaceHeight(shape, x, z);
                    BlockType surfaceBlock = surface < 0 ? BlockType.Sand : BlockType.Grass;

                    for (int y = PATCH_BOTTOM; y <= surface; y++)
                    {
                        int3 position = patchOrigin + new int3(x, y, z);
                        blocks.Add(position, y == surface ? surfaceBlock : BlockType.Stone);
                    }

                    for (int y = surface + 1; y <= 0; y++)
                        blocks.Add(patchOrigin + new int3(x, y, z), BlockType.Water);
                }
            }

            return blocks;
        }

        private int SurfaceHeight(SurfaceShape shape, int x, int z)
        {
            switch (shape)
            {
                case SurfaceShape.FlatLand:
                    return 0;

                case SurfaceShape.FlatWater:
                    return -WATER_DEPTH;

                case SurfaceShape.SteppedShore:
                    int step = z >= 0 ? SHORE_STEP : 0;

                    return math.clamp(x + step, -WATER_DEPTH, MAX_SHORE_HEIGHT);

                default:
                    throw new ArgumentOutOfRangeException(nameof(shape), shape, null);
            }
        }

        private Dictionary<int3, Dictionary<int3, BlockType>> GroupBlocks(Dictionary<int3, BlockType> blocks)
        {
            Dictionary<int3, Dictionary<int3, BlockType>> chunks = new Dictionary<int3, Dictionary<int3, BlockType>>();

            foreach (KeyValuePair<int3, BlockType> block in blocks)
            {
                int3 chunk = default(ChunkCoordinates).ToChunk(block.Key);

                if (chunks.TryGetValue(chunk, out Dictionary<int3, BlockType> chunkBlocks) == false)
                {
                    chunkBlocks = new Dictionary<int3, BlockType>();
                    chunks.Add(chunk, chunkBlocks);
                }

                chunkBlocks.Add(block.Key, block.Value);
            }

            return chunks;
        }

        private void StoreChunks(ChunkStore store, Dictionary<int3, Dictionary<int3, BlockType>> chunks)
        {
            HashSet<int3> residentChunks = new HashSet<int3>();

            foreach (int3 chunk in chunks.Keys)
            {
                residentChunks.Add(chunk);

                for (int neighbour = 0; neighbour < ChunkNeighbours.COUNT; neighbour++)
                    residentChunks.Add(chunk + default(ChunkNeighbours).OffsetOf(neighbour));
            }

            foreach (int3 chunk in residentChunks)
                _chunkTestFactory.StoreUniform(store, chunk, BlockType.Air);

            foreach (KeyValuePair<int3, Dictionary<int3, BlockType>> chunk in chunks)
                _chunkTestFactory.StoreWithBlocks(store, chunk.Key, BlockType.Air, chunk.Value);
        }

        private void AssertStoredBlocks(ChunkStoreView world, Dictionary<int3, BlockType> blocks)
        {
            foreach (KeyValuePair<int3, BlockType> block in blocks)
                Assert.That(world.GetBlock(block.Key), Is.EqualTo(block.Value), "Block " + block.Key);
        }

        private void AssertResidentNeighbours(ChunkStore store, int3 chunk)
        {
            for (int neighbour = 0; neighbour < ChunkNeighbours.COUNT; neighbour++)
            {
                int3 coordinate = chunk + default(ChunkNeighbours).OffsetOf(neighbour);
                Assert.That(store.IsResident(coordinate), Is.True, "Missing neighbour " + coordinate);
            }
        }

        private void AddTriangles(
            List<string> destination,
            NativeList<ChunkVertex> vertices,
            NativeList<int> indices,
            int3 chunkOrigin,
            int3 patchOrigin
        )
        {
            Assert.That(indices.Length % INDICES_PER_TRIANGLE, Is.EqualTo(0));

            for (int index = 0; index < indices.Length; index += INDICES_PER_TRIANGLE)
            {
                string first = VertexSignature(vertices[indices[index]], chunkOrigin, patchOrigin);
                string second = VertexSignature(vertices[indices[index + 1]], chunkOrigin, patchOrigin);
                string third = VertexSignature(vertices[indices[index + 2]], chunkOrigin, patchOrigin);
                destination.Add(TriangleSignature(first, second, third));
            }
        }

        private string VertexSignature(ChunkVertex vertex, int3 chunkOrigin, int3 patchOrigin)
        {
            float3 position = (float3)chunkOrigin + vertex.Position - (float3)patchOrigin;
            float3 normal = vertex.Normal;
            Color32 color = vertex.Color;

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0:R},{1:R},{2:R}/{3:R},{4:R},{5:R}/{6},{7},{8},{9}",
                position.x, position.y, position.z,
                normal.x, normal.y, normal.z,
                color.r, color.g, color.b, color.a
            );
        }

        private string TriangleSignature(string first, string second, string third)
        {

            string signature = first + "|" + second + "|" + third;
            string secondStart = second + "|" + third + "|" + first;
            string thirdStart = third + "|" + first + "|" + second;

            if (StringComparer.Ordinal.Compare(secondStart, signature) < 0)
                signature = secondStart;

            if (StringComparer.Ordinal.Compare(thirdStart, signature) < 0)
                signature = thirdStart;

            return signature;
        }

        public enum SurfaceShape
        {
            FlatLand,
            FlatWater,
            SteppedShore
        }

        private sealed class MeshTriangles
        {
            public List<string> OpaqueTriangles { get; } = new List<string>();
            public List<string> WaterTriangles { get; } = new List<string>();
        }
    }
}

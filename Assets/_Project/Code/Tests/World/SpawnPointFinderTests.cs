using System.Collections.Generic;
using _Project.Code.Editor.Content;
using _Project.Code.Server.Features.Players;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using NUnit.Framework;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.World
{
    [TestFixture]
    public sealed class SpawnPointFinderTests
    {
        private const int SEED_WITH_A_STEP_AT_THE_FIRST_SPAWN = -1856330521;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 2.125f;
        private const int CHECKED_PLAYERS = 40;

        private readonly AuthoringComposition _composition = new AuthoringComposition();
        private readonly MovementBody _player = new MovementBody { Radius = PLAYER_RADIUS, Height = PLAYER_HEIGHT };
        private SpawnSettings _spawn;
        private GeneratedWorld _world;

        [SetUp]
        public void SetUp()
        {
            _spawn = ScriptableObject.CreateInstance<SpawnSettings>();
        }

        [TearDown]
        public void TearDown()
        {
            _world?.Dispose();
            Object.DestroyImmediate(_spawn);
        }

        [TestCase(SEED_WITH_A_STEP_AT_THE_FIRST_SPAWN, TestCourse.ON)]
        [TestCase(SEED_WITH_A_STEP_AT_THE_FIRST_SPAWN, TestCourse.OFF)]
        [TestCase(12345, TestCourse.ON)]
        [TestCase(1, TestCourse.OFF)]
        [TestCase(777, TestCourse.OFF)]
        public void EveryPlayer_SpawnsStandingOnGroundWithRoomUpToTheHead(int seed, int testCourse)
        {
            TerrainParams terrain = _composition.Get<TerrainParamsFactory>().Create();
            terrain.TestCourse = testCourse;
            WorldSeed worldSeed = new WorldSeed();
            worldSeed.Assign(seed, terrain);
            _world = new GeneratedWorld(seed, terrain, _composition.Get<BlockProperties>());
            SpawnPointFinder finder = new SpawnPointFinder(worldSeed, _spawn, _composition.Get<BlockProperties>());

            for (int clientId = 0; clientId < CHECKED_PLAYERS; clientId++)
            {
                float3 feet = finder.FindFor(clientId, _player);
                bool isInsideBlocks = default(VoxelBox).IsBlocked(_world, feet, _player.Radius, _player.Height, out _, out _);
                bool isStanding = default(VoxelBox).IsSupported(_world, feet, _player.Radius);

                Assert.That(isInsideBlocks, Is.False, "Client " + clientId + " at " + feet + " starts inside a block");
                Assert.That(isStanding, Is.True, "Client " + clientId + " at " + feet + " has no ground under the feet");
            }
        }

        private sealed class GeneratedWorld : IWorld
        {
            private readonly Dictionary<int3, NativeArray<byte>> _chunks = new Dictionary<int3, NativeArray<byte>>();
            private readonly int _seed;
            private readonly TerrainParams _terrain;
            private readonly BlockProperties _blocks;

            public GeneratedWorld(int seed, TerrainParams terrain, BlockProperties blocks)
            {
                _seed = seed;
                _terrain = terrain;
                _blocks = blocks;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                NativeArray<byte> chunk = ChunkAt(default(ChunkCoordinates).ToChunk(worldPosition));
                int3 local = default(ChunkCoordinates).ToLocal(worldPosition);

                return (BlockType)chunk[default(PackedVoxels).IndexOf(local)];
            }

            public bool IsSolid(int3 worldPosition)
            {
                return _blocks.IsSolid[(int)GetBlock(worldPosition)];
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }

            public void Dispose()
            {
                foreach (NativeArray<byte> chunk in _chunks.Values)
                    chunk.Dispose();

                _chunks.Clear();
            }

            private NativeArray<byte> ChunkAt(int3 chunkCoordinate)
            {
                if (_chunks.TryGetValue(chunkCoordinate, out NativeArray<byte> chunk))
                    return chunk;

                chunk = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);
                TerrainGenerationJob job = new TerrainGenerationJob
                {
                    ChunkCoordinate = chunkCoordinate,
                    Seed = _seed,
                    Terrain = _terrain,
                    Blocks = chunk
                };
                job.Run();
                _chunks.Add(chunkCoordinate, chunk);

                return chunk;
            }
        }
    }
}

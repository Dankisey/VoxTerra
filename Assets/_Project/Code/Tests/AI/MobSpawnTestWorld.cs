using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    public sealed class MobSpawnTestWorld : IWorld
    {
        public const int SURFACE = 10;
        public const float FEET = SURFACE + 1;

        private readonly HashSet<int3> _missingChunks = new HashSet<int3>();
        private readonly HashSet<int3> _solidBlocks = new HashSet<int3>();
        private readonly TerrainParamsFactory _terrainParamsFactory;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSpawnTestWorld()
        {
            _terrainParamsFactory = _testComposition.Get<TerrainParamsFactory>();
        }

        public int SurfaceHeight { get; set; } = SURFACE;
        public bool HasGround { get; set; } = true;

        public WorldSeed CreateSeed(int value)
        {
            TerrainParams terrain = _terrainParamsFactory.Create();
            terrain.BaseHeight = SurfaceHeight;
            terrain.Amplitude = 0;
            terrain.SeaLevel = 0;
            WorldSeed seed = new WorldSeed();
            seed.Assign(value, terrain);

            return seed;
        }

        public bool IsResident(int3 chunkCoordinate)
        {
            return _missingChunks.Contains(chunkCoordinate) == false;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            bool isSolid = IsResident(default(ChunkCoordinates).ToChunk(worldPosition)) == false
                || worldPosition.y < 0
                || _solidBlocks.Contains(worldPosition)
                || (HasGround && worldPosition.y <= SurfaceHeight);

            return isSolid ? BlockType.Stone : BlockType.Air;
        }

        public bool IsSolid(int3 worldPosition)
        {
            return GetBlock(worldPosition) == BlockType.Stone;
        }

        public void ExcludeChunk(int3 chunk)
        {
            _missingChunks.Add(chunk);
        }

        public void IncludeChunk(int3 chunk)
        {
            _missingChunks.Remove(chunk);
        }

        public void RemoveBlock(int3 position)
        {
            _solidBlocks.Remove(position);
        }

        public void PlaceBlocksInBox(int3 first, int3 last)
        {
            for (int y = first.y; y <= last.y; y++)
            {
                for (int z = first.z; z <= last.z; z++)
                {
                    for (int x = first.x; x <= last.x; x++)
                        _solidBlocks.Add(new int3(x, y, z));
                }
            }
        }
    }
}

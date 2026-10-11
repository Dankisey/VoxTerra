using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Tests.World
{
    /// <remarks>Чанки набиваются руками, а не генератором: предмет тестов хранилища и мешера — упаковка, адресация и грани.</remarks>
    public static class ChunkTestFactory
    {
        public static void StoreUniform(ChunkStore store, int3 chunkCoordinate, BlockType fill)
        {
            StoreWithBlocks(store, chunkCoordinate, fill, new Dictionary<int3, BlockType>());
        }

        /// <summary>Точечные блоки задаются в <b>мировых</b> координатах.</summary>
        public static void StoreWithBlocks(
            ChunkStore store,
            int3 chunkCoordinate,
            BlockType fill,
            Dictionary<int3, BlockType> blocksByWorldPosition
        )
        {
            NativeArray<byte> blocks = new NativeArray<byte>(WorldConstants.CHUNK_VOLUME, Allocator.Persistent);

            try
            {
                for (int block = 0; block < blocks.Length; block++)
                    blocks[block] = (byte)fill;

                int3 origin = ChunkCoordinates.ToWorldOrigin(chunkCoordinate);

                foreach (KeyValuePair<int3, BlockType> block in blocksByWorldPosition)
                    blocks[PackedVoxels.IndexOf(block.Key - origin)] = (byte)block.Value;

                store.StoreGenerated(chunkCoordinate, blocks);
            }
            finally
            {
                blocks.Dispose();
            }
        }

        /// <summary>Хэш FNV-1a по массиву блоков. Им ловится любое изменение генератора.</summary>
        public static uint HashOf(NativeArray<byte> blocks)
        {
            const uint OFFSET_BASIS = 2166136261u;
            const uint PRIME = 16777619u;

            uint hash = OFFSET_BASIS;

            for (int block = 0; block < blocks.Length; block++)
            {
                hash ^= blocks[block];
                hash *= PRIME;
            }

            return hash;
        }
    }
}

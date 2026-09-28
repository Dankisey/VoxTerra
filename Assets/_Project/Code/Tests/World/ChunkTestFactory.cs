using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Tests.World
{
    /// <summary>
    /// Сборка синтетических чанков для тестов слоя мира.
    /// </summary>
    /// <remarks>
    /// Тесты хранилища и мешера не должны зависеть от генератора: их предмет — упаковка,
    /// адресация и грани, а не рельеф. Поэтому чанк здесь набивается руками: заливка одним
    /// типом плюс точечные исключения.
    /// </remarks>
    public static class ChunkTestFactory
    {
        /// <summary>Кладёт в хранилище чанк, целиком залитый одним типом блока.</summary>
        public static void StoreUniform(ChunkStore store, int3 chunkCoordinate, BlockType fill)
        {
            StoreWithBlocks(store, chunkCoordinate, fill, new Dictionary<int3, BlockType>());
        }

        /// <summary>
        /// Кладёт в хранилище чанк с заливкой и точечными блоками, заданными
        /// в <b>мировых</b> координатах.
        /// </summary>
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

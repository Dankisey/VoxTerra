using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>Чтение блоков хранилища изнутри задания Burst.</summary>
    /// <remarks>
    /// Тот же <see cref="ChunkStoreView"/>, что у мешера, и нативная копия таблицы твёрдости:
    /// managed-таблица <see cref="BlockProperties.IsSolid"/> в задание не передаётся. Пока задание
    /// идёт, хранилище менять нельзя — тот, кто его запустил, дожидается конца до правок мира.
    /// </remarks>
    public readonly struct ChunkBlockReader : IBlockReader
    {
        private readonly ChunkStoreView _chunks;

        [ReadOnly] private readonly NativeArray<bool> _isSolid;

        public ChunkBlockReader(ChunkStoreView chunks, NativeArray<bool> isSolid)
        {
            _chunks = chunks;
            _isSolid = isSolid;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return _chunks.GetBlock(worldPosition);
        }

        public bool IsSolid(int3 worldPosition)
        {
            return _isSolid[(int)_chunks.GetBlock(worldPosition)];
        }

        /// <summary>Чанк целиком из одного типа блоков; <paramref name="isSolid"/> — твёрд ли этот тип.</summary>
        public bool TryGetUniformChunk(int3 chunkCoordinate, out bool isSolid)
        {
            bool isUniform = _chunks.TryGetUniformType(chunkCoordinate, out BlockType blockType);
            isSolid = isUniform && _isSolid[(int)blockType];

            return isUniform;
        }
    }
}

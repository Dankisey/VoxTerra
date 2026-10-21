using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{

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

        public bool TryGetUniformChunk(int3 chunkCoordinate, out bool isSolid)
        {
            bool isUniform = _chunks.TryGetUniformType(chunkCoordinate, out BlockType blockType);
            isSolid = isUniform && _isSolid[(int)blockType];

            return isUniform;
        }
    }
}

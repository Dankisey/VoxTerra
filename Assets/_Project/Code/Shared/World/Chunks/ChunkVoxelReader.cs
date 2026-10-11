using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>Чтение блока по мировой координате из сырых контейнеров хранилища.</summary>
    /// <remarks>
    /// Общее для <see cref="ChunkStore"/> на главном потоке и <see cref="ChunkStoreView"/> в задании:
    /// разъехавшиеся копии показали бы мешеру не тот мир, что видит симуляция.
    /// </remarks>
    public static class ChunkVoxelReader
    {
        public static BlockType Read(
            int3 worldPosition,
            in NativeArray<byte> packed,
            in NativeArray<byte> palettes,
            in NativeHashMap<int3, int> slotByChunk,
            in NativeHashMap<int3, byte> uniformChunks
        )
        {
            if (worldPosition.y < 0)
                return BlockType.Stone;

            if (worldPosition.y >= WorldConstants.WORLD_HEIGHT_BLOCKS)
                return BlockType.Air;

            int3 chunkCoordinate = ChunkCoordinates.ToChunk(worldPosition);

            if (uniformChunks.TryGetValue(chunkCoordinate, out byte uniformType))
                return (BlockType)uniformType;

            if (slotByChunk.TryGetValue(chunkCoordinate, out int slot) == false)
                return BlockType.Stone;

            int voxelIndex = PackedVoxels.IndexOf(ChunkCoordinates.ToLocal(worldPosition));
            byte paletteIndex = PackedVoxels.Read(packed, slot * WorldConstants.PACKED_BYTES_PER_CHUNK, voxelIndex);

            return (BlockType)palettes[slot * WorldConstants.MAX_PALETTE_SIZE + paletteIndex];
        }
    }
}

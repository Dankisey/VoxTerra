using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>
    /// Чтение блока по мировой координате из сырых контейнеров хранилища.
    /// </summary>
    /// <remarks>
    /// Вынесено отдельно, потому что читают одни и те же данные двое: сам
    /// <see cref="ChunkStore"/> с главного потока и <see cref="ChunkStoreView"/> изнутри
    /// job'а. Разъехавшиеся копии этого кода означали бы, что мешер видит мир не таким,
    /// каким его видит симуляция.
    ///
    /// Запрос тотален: «не знаю» он не возвращает никогда. Ниже мира и в нерезидентном
    /// чанке — камень, выше мира — воздух. Из систем движения тем самым исчезает ветка
    /// «а если чанка нет», и провалиться сквозь мир становится невозможно. Подстановка
    /// воздуха выше мира нужна отдельно: без неё общее правило вернуло бы камень,
    /// и небо стало бы сплошной крышей.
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

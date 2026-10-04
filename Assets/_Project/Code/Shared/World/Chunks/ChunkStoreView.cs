using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>
    /// Доступ к вокселям всего мира на чтение, пригодный для передачи в job.
    /// </summary>
    /// <remarks>
    /// Именно он позволяет мешеру читать соседние чанки, не выходя из job'а: сосед берётся
    /// по мировой координате, и граница чанка обрабатывается тем же кодом, что и середина.
    ///
    /// Вид держит те же нативные контейнеры, что и <see cref="ChunkStore"/>, поэтому живёт
    /// ровно столько, сколько живёт хранилище, и не должен переживать выгрузку чанков,
    /// по которым бежит job.
    /// </remarks>
    public readonly struct ChunkStoreView
    {
        [ReadOnly] private readonly NativeArray<byte> _packed;
        [ReadOnly] private readonly NativeArray<byte> _palettes;
        [ReadOnly] private readonly NativeHashMap<int3, int> _slotByChunk;
        [ReadOnly] private readonly NativeHashMap<int3, byte> _uniformChunks;

        public ChunkStoreView(
            NativeArray<byte> packed,
            NativeArray<byte> palettes,
            NativeHashMap<int3, int> slotByChunk,
            NativeHashMap<int3, byte> uniformChunks
        )
        {
            _packed = packed;
            _palettes = palettes;
            _slotByChunk = slotByChunk;
            _uniformChunks = uniformChunks;
        }

        public BlockType GetBlock(int3 worldPosition)
        {
            return ChunkVoxelReader.Read(worldPosition, _packed, _palettes, _slotByChunk, _uniformChunks);
        }

        /// <summary>Чанк целиком из одного типа блоков — какого; <c>false</c> — чанк неоднороден или не прогружен.</summary>
        public bool TryGetUniformType(int3 chunkCoordinate, out BlockType blockType)
        {
            bool isUniform = _uniformChunks.TryGetValue(chunkCoordinate, out byte value);
            blockType = (BlockType)value;

            return isUniform;
        }
    }
}

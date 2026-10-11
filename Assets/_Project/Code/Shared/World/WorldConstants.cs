namespace _Project.Code.Shared.World
{
    /// <summary>Ни одно из этих чисел не должно встречаться в коде литералом.</summary>
    public static class WorldConstants
    {
        /// <summary>Обязана быть степенью двойки: на сдвиге и маске стоит вся адресация.</summary>
        public const int CHUNK_SIZE = 32;

        public const int CHUNK_SIZE_SHIFT = 5;

        public const int CHUNK_SIZE_MASK = CHUNK_SIZE - 1;

        public const int CHUNK_SIZE_SQUARED = CHUNK_SIZE * CHUNK_SIZE;

        public const int CHUNK_VOLUME = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE;

        public const int WORLD_HEIGHT_BLOCKS = 256;

        public const int WORLD_HEIGHT_CHUNKS = WORLD_HEIGHT_BLOCKS / CHUNK_SIZE;

        /// <summary>Задаёт и предел типов блоков в чанке, и размер неоднородного чанка.</summary>
        public const int PALETTE_BITS = 4;

        public const int MAX_PALETTE_SIZE = 1 << PALETTE_BITS;

        public const int PACKED_BYTES_PER_CHUNK = CHUNK_VOLUME * PALETTE_BITS / 8;
    }
}

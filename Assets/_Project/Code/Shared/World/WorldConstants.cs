namespace _Project.Code.Shared.World
{
    /// <summary>
    /// Размеры воксельного мира. Ни одно из этих чисел не должно встречаться в коде литералом.
    /// </summary>
    /// <remarks>
    /// Масштаб выбран так, что блок, юнит Unity и метр — одно и то же: координата вокселя
    /// и мировая координата совпадают один в один, и переводить между ними нечего.
    ///
    /// Сторона чанка — степень двойки, и на этом стоит вся адресация: координата чанка
    /// получается арифметическим сдвигом <c>world &gt;&gt; CHUNK_SIZE_SHIFT</c>, локальная —
    /// маской <c>world &amp; CHUNK_SIZE_MASK</c>. Обычное деление здесь не годится: в C# оно
    /// округляет к нулю, и <c>-1 / 32</c> даёт <c>0</c> вместо нужного <c>-1</c>.
    /// Меняешь <see cref="CHUNK_SIZE"/> — он обязан остаться степенью двойки.
    ///
    /// Чисел рельефа здесь нет: уровень моря, базовая высота, амплитуда и высота коренной
    /// породы лежат в <c>TerrainParams</c>, потому что их крутят из инспектора и рассылают
    /// клиентам. Здесь остались только размеры, зашитые в адресацию и в формат данных.
    ///
    /// Числа рельефа при этом абсолютны и сознательно не выводятся из
    /// <see cref="WORLD_HEIGHT_BLOCKS"/>. Только при этом условии потолок мира можно поднять,
    /// не перегенерировав все существующие сиды: подъём добавит пустое небо и не тронет
    /// ни одного уже сгенерированного блока.
    /// </remarks>
    public static class WorldConstants
    {
        /// <summary>Сторона чанка в блоках. Обязана быть степенью двойки.</summary>
        public const int CHUNK_SIZE = 32;

        /// <summary>Сдвиг, переводящий мировую координату блока в координату чанка.</summary>
        public const int CHUNK_SIZE_SHIFT = 5;

        /// <summary>Маска, выделяющая локальную координату блока внутри чанка.</summary>
        public const int CHUNK_SIZE_MASK = CHUNK_SIZE - 1;

        /// <summary>Площадь слоя чанка в блоках.</summary>
        public const int CHUNK_SIZE_SQUARED = CHUNK_SIZE * CHUNK_SIZE;

        /// <summary>Число вокселей в чанке.</summary>
        public const int CHUNK_VOLUME = CHUNK_SIZE * CHUNK_SIZE * CHUNK_SIZE;

        /// <summary>Высота мира в блоках. Расширяема вверх без перегенерации существующих миров.</summary>
        public const int WORLD_HEIGHT_BLOCKS = 256;

        /// <summary>Число слоёв чанков по вертикали.</summary>
        public const int WORLD_HEIGHT_CHUNKS = WORLD_HEIGHT_BLOCKS / CHUNK_SIZE;

        /// <summary>Бит на индекс палитры: до 16 типов блоков на чанк, 16 КБ на неоднородный чанк.</summary>
        public const int PALETTE_BITS = 4;

        /// <summary>Максимальное число разных типов блоков в одном чанке.</summary>
        public const int MAX_PALETTE_SIZE = 1 << PALETTE_BITS;

        /// <summary>Размер упакованных вокселей одного чанка в байтах.</summary>
        public const int PACKED_BYTES_PER_CHUNK = CHUNK_VOLUME * PALETTE_BITS / 8;
    }
}

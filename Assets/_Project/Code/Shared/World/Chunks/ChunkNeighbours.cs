using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>
    /// Все двадцать шесть соседей чанка: шесть граневых, двенадцать рёберных
    /// и восемь угловых.
    /// </summary>
    /// <remarks>
    /// Соседей именно 26, а не 6, и это не педантизм. Затенение углов в мешере смотрит
    /// не только за грань, но и вбок, и по диагонали от неё, — то есть у блока на ребре
    /// чанка оно читает рёберного соседа, а у блока в углу чанка ещё и углового.
    /// Нерезидентный чанк отвечает камнем, поэтому чанк, замешированный до прихода
    /// <b>диагонального</b> соседа, получает лишнюю тень на угловом кваде, и сама она
    /// не сходит: перемеширования никто не просил.
    ///
    /// Смещения считаются из индекса арифметикой, а не лежат таблицей: статический
    /// managed-массив в Burst-задании недоступен, а этим же перечислением пользуется
    /// конвейер, а с появлением правок мира — и применение дельт.
    /// </remarks>
    public static class ChunkNeighbours
    {
        /// <summary>Число соседей чанка: куб три на три без самого чанка.</summary>
        public const int COUNT = 26;

        /// <summary>Индекс центра куба три на три, который и пропускается.</summary>
        private const int CENTER_INDEX = 13;

        private const int SIDE = 3;

        /// <summary>Координата центральной клетки куба по каждой оси: вычитается, чтобы смещения шли от −1 до 1.</summary>
        private const int CENTER_CELL = 1;

        /// <summary>Смещение соседа с заданным индексом, от 0 до <see cref="COUNT"/> минус один.</summary>
        public static int3 OffsetOf(int index)
        {
            int cell = index < CENTER_INDEX ? index : index + 1;
            int3 cellInCube = new int3(cell % SIDE, cell / SIDE % SIDE, cell / (SIDE * SIDE));

            return cellInCube - CENTER_CELL;
        }
    }
}

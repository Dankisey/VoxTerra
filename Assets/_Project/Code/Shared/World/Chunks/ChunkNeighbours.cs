using Unity.Mathematics;

namespace _Project.Code.Shared.World.Chunks
{
    /// <summary>Все двадцать шесть соседей чанка: шесть граневых, двенадцать рёберных и восемь угловых.</summary>
    /// <remarks>Смещения считаются из индекса арифметикой, а не таблицей: статический managed-массив в Burst-задании недоступен.</remarks>
    public static class ChunkNeighbours
    {
        public const int COUNT = 26;

        private const int CENTER_INDEX = 13;

        private const int SIDE = 3;

        private const int CENTER_CELL = 1;

        public static int3 OffsetOf(int index)
        {
            int cell = index < CENTER_INDEX ? index : index + 1;
            int3 cellInCube = new int3(cell % SIDE, cell / SIDE % SIDE, cell / (SIDE * SIDE));

            return cellInCube - CENTER_CELL;
        }
    }
}

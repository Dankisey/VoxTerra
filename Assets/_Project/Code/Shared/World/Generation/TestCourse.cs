using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>Отладочный полигон у точки появления: ровная площадка и стены известной высоты.</summary>
    /// <remarks>
    /// Плавный рельеф почти не даёт уступов выше блока, а ставить блоки игра ещё не умеет. Полигон
    /// поднимает высоту колонн генератором, поэтому сервер и клиент строят его одинаково из тех же
    /// параметров рельефа, без сетевых правок мира. Площадка лежит на высоте поверхности в начале
    /// координат — там, где появляется игрок, — и начинается в нескольких блоках по +X от него.
    /// Стены подходят со стороны −X и по бокам, у каждой площадка сверху в 4 блока вглубь.
    /// Только целочисленная арифметика: генерация обязана совпадать бит в бит.
    /// </remarks>
    public static class TestCourse
    {
        public const int OFF = 0;
        public const int ON = 1;

        private const int PAD_MIN_X = 4;
        private const int PAD_MAX_X = 51;
        private const int PAD_HALF_WIDTH_Z = 12;
        private const int WALL_HALF_WIDTH_Z = 6;
        private const int WALL_DEPTH_X = 4;

        /// <summary>Начала стен по X: ступень, подтягивание, короткое и длинное лазание, непосильная башня.</summary>
        /// <remarks>Два массива чисел, а не массив структур: Burst читает статические массивы только из литералов.</remarks>
        private static readonly int[] _wallStarts = { 8, 16, 24, 32, 42 };

        /// <summary>Высоты тех же стен над площадкой, в блоках.</summary>
        private static readonly int[] _wallHeights = { 1, 2, 3, 6, 14 };

        public static bool IsOn(TerrainParams terrain)
        {
            return terrain.TestCourse != OFF;
        }

        /// <summary>Высота поверхности колонны с учётом полигона.</summary>
        /// <param name="naturalHeight">Высота той же колонны без полигона.</param>
        /// <param name="padHeight">Высота поверхности в начале координат: на ней лежит площадка.</param>
        public static int SurfaceHeight(int column, int row, int naturalHeight, int padHeight)
        {
            bool isOnPad = column >= PAD_MIN_X && column <= PAD_MAX_X && math.abs(row) <= PAD_HALF_WIDTH_Z;

            if (isOnPad == false)
                return naturalHeight;

            return padHeight + WallHeightAt(column, row);
        }

        private static int WallHeightAt(int column, int row)
        {
            if (math.abs(row) > WALL_HALF_WIDTH_Z)
                return 0;

            for (int index = 0; index < _wallStarts.Length; index++)
            {
                int start = _wallStarts[index];
                bool isInWall = column >= start && column < start + WALL_DEPTH_X;

                if (isInWall)
                    return _wallHeights[index];
            }

            return 0;
        }
    }
}

using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>Отладочный полигон у точки появления: ровная площадка, стены известной высоты, уступ грани, карниз, бассейн и восходящий поток.</summary>
    /// <remarks>
    /// Плавный рельеф почти не даёт уступов выше блока, а ставить блоки игра ещё не умеет. Полигон
    /// поднимает высоту колонн генератором, поэтому сервер и клиент строят его одинаково из тех же
    /// параметров рельефа, без сетевых правок мира. Площадка лежит на высоте поверхности в начале
    /// координат — там, где появляется игрок, — и начинается в нескольких блоках по +X от него.
    /// Стены подходят со стороны −X и по бокам, у каждой площадка сверху. Только целочисленная
    /// арифметика: генерация обязана совпадать бит в бит.
    /// </remarks>
    public static class TestCourse
    {
        public const int OFF = 0;
        public const int ON = 1;

        private const int PAD_MIN_X = 4;
        private const int PAD_MAX_X = 63;
        private const int PAD_HALF_WIDTH_Z = 12;
        private const int WALL_HALF_WIDTH_Z = 6;
        private const int WALL_DEPTH_X = 4;

        /// <summary>У этой стены грань с Z от <see cref="STEPPED_FROM_ROW"/> отступает на блок: уступ при движении вбок.</summary>
        private const int STEPPED_WALL_INDEX = 3;
        private const int STEPPED_FROM_ROW = 1;

        /// <summary>У этой стены перед гранью висит карниз в блок.</summary>
        private const int OVERHANG_WALL_INDEX = 5;

        /// <summary>Высота нижней грани карниза над площадкой, в блоках: из прыжка до него не дотянуться, только долезть.</summary>
        private const int OVERHANG_HEIGHT = 6;

        /// <summary>Бассейн в площадке сбоку от стен: вода вровень с площадкой, глубже роста игрока, с каменным дном.</summary>
        private const int POOL_MIN_X = 10;
        private const int POOL_MAX_X = 29;
        private const int POOL_MIN_Z = -12;
        private const int POOL_MAX_Z = -8;
        private const int POOL_DEPTH = 4;

        /// <summary>Ров сбоку от стен: два пустых блока, прыжок пути — три блока от отрыва до посадки.</summary>
        private const int JUMP_GAP_MIN_X = 46;
        private const int JUMP_GAP_MAX_X = 47;
        private const int JUMP_GAP_MIN_Z = 8;
        private const int JUMP_GAP_MAX_Z = 12;
        private const int JUMP_GAP_DEPTH = 4;

        /// <summary>Столб восходящего потока за краем площадки со стороны +Z: от земли до высоты над площадкой.</summary>
        /// <remarks>Широкий, чтобы медленный планер мог кружить в нём: на 6 м/с круг в полном крене — около 13 м.</remarks>
        private const int UPDRAFT_MIN_X = 26;
        private const int UPDRAFT_MAX_X = 40;
        private const int UPDRAFT_MIN_Z = 14;
        private const int UPDRAFT_MAX_Z = 28;
        private const int UPDRAFT_TOP = 40;

        private const int SHALLOW_OVERHANG_DEPTH = 1;
        private const int DEEP_OVERHANG_DEPTH = 2;
        private const int DEEP_OVERHANG_FROM_ROW = 0;

        /// <summary>Начала стен по X: ступень, подтягивание, короткое лазание, стена с уступом грани, непосильная башня, стена с карнизом.</summary>
        /// <remarks>Два массива чисел, а не массив структур: Burst читает статические массивы только из литералов.</remarks>
        private static readonly int[] _wallStarts = { 8, 16, 24, 32, 42, 54 };

        /// <summary>Высоты тех же стен над площадкой, в блоках.</summary>
        private static readonly int[] _wallHeights = { 1, 2, 3, 6, 14, 10 };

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

        /// <summary>Висит ли в этой точке блок карниза: слой в блок толщиной перед гранью стены.</summary>
        /// <remarks>С отрицательной стороны Z карниз выступает на блок — через него перелезают; с другой на два — под ним срываются.</remarks>
        public static bool IsOverhangBlock(int3 worldPosition, int padHeight)
        {
            bool isAtOverhangHeight = worldPosition.y == padHeight + OVERHANG_HEIGHT;
            bool isAlongWall = math.abs(worldPosition.z) <= WALL_HALF_WIDTH_Z;

            if (isAtOverhangHeight == false || isAlongWall == false)
                return false;

            int wallFace = _wallStarts[OVERHANG_WALL_INDEX];
            int depth = worldPosition.z >= DEEP_OVERHANG_FROM_ROW ? DEEP_OVERHANG_DEPTH : SHALLOW_OVERHANG_DEPTH;

            return worldPosition.x < wallFace && worldPosition.x >= wallFace - depth;
        }

        /// <summary>Вода бассейна: верхний блок воды — верх площадки, поверхность вровень с ней.</summary>
        public static bool IsPoolWater(int3 worldPosition, int padHeight)
        {
            bool isInPoolDepth = worldPosition.y <= padHeight && worldPosition.y > padHeight - POOL_DEPTH;

            return isInPoolDepth && IsOverPool(worldPosition);
        }

        /// <summary>Поток полигона: генератор ставит его только на место воздуха, рельеф под ним прежний.</summary>
        public static bool IsUpdraft(int3 worldPosition, int padHeight)
        {
            bool isAlongX = worldPosition.x >= UPDRAFT_MIN_X && worldPosition.x <= UPDRAFT_MAX_X;
            bool isAlongZ = worldPosition.z >= UPDRAFT_MIN_Z && worldPosition.z <= UPDRAFT_MAX_Z;
            bool isLowEnough = worldPosition.y <= padHeight + UPDRAFT_TOP;

            return isAlongX && isAlongZ && isLowEnough;
        }

        /// <summary>Дно бассейна: камень под водой, чтобы пещера не открыла под ним пустоту.</summary>
        public static bool IsPoolFloor(int3 worldPosition, int padHeight)
        {
            return worldPosition.y == padHeight - POOL_DEPTH && IsOverPool(worldPosition);
        }

        public static bool IsJumpGap(int3 worldPosition, int padHeight)
        {
            bool isOverFloor = worldPosition.y > padHeight - JUMP_GAP_DEPTH && worldPosition.y <= padHeight;

            return isOverFloor && IsOverJumpGap(worldPosition);
        }

        public static bool IsJumpGapFloor(int3 worldPosition, int padHeight)
        {
            return worldPosition.y == padHeight - JUMP_GAP_DEPTH && IsOverJumpGap(worldPosition);
        }

        private static bool IsOverJumpGap(int3 worldPosition)
        {
            bool isAlongX = worldPosition.x >= JUMP_GAP_MIN_X && worldPosition.x <= JUMP_GAP_MAX_X;
            bool isAlongZ = worldPosition.z >= JUMP_GAP_MIN_Z && worldPosition.z <= JUMP_GAP_MAX_Z;

            return isAlongX && isAlongZ;
        }

        private static bool IsOverPool(int3 worldPosition)
        {
            bool isAlongX = worldPosition.x >= POOL_MIN_X && worldPosition.x <= POOL_MAX_X;
            bool isAlongZ = worldPosition.z >= POOL_MIN_Z && worldPosition.z <= POOL_MAX_Z;

            return isAlongX && isAlongZ;
        }

        private static int WallHeightAt(int column, int row)
        {
            if (math.abs(row) > WALL_HALF_WIDTH_Z)
                return 0;

            for (int index = 0; index < _wallStarts.Length; index++)
            {
                bool isSteppedBack = index == STEPPED_WALL_INDEX && row >= STEPPED_FROM_ROW;
                int start = isSteppedBack ? _wallStarts[index] + 1 : _wallStarts[index];
                bool isInWall = column >= start && column < _wallStarts[index] + WALL_DEPTH_X;

                if (isInWall)
                    return _wallHeights[index];
            }

            return 0;
        }
    }
}

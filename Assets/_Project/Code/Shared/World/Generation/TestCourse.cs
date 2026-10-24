using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{

    public readonly struct TestCourse
    {
        public const int OFF = 0;
        public const int ON = 1;

        private const int PAD_MIN_X = 4;
        private const int PAD_MAX_X = 63;
        private const int PAD_HALF_WIDTH_Z = 12;
        private const int WALL_HALF_WIDTH_Z = 6;
        private const int WALL_DEPTH_X = 4;

        private const int STEPPED_WALL_INDEX = 3;
        private const int STEPPED_FROM_ROW = 1;

        private const int OVERHANG_WALL_INDEX = 5;

        private const int OVERHANG_HEIGHT = 6;

        private const int POOL_MIN_X = 10;
        private const int POOL_MAX_X = 29;
        private const int POOL_MIN_Z = -12;
        private const int POOL_MAX_Z = -8;
        private const int POOL_DEPTH = 4;

        private const int JUMP_GAP_MIN_X = 46;
        private const int JUMP_GAP_MAX_X = 47;
        private const int JUMP_GAP_MIN_Z = 8;
        private const int JUMP_GAP_MAX_Z = 12;
        private const int JUMP_GAP_DEPTH = 4;

        private const int UPDRAFT_MIN_X = 26;
        private const int UPDRAFT_MAX_X = 40;
        private const int UPDRAFT_MIN_Z = 14;
        private const int UPDRAFT_MAX_Z = 28;
        private const int UPDRAFT_TOP = 40;

        private const int SHALLOW_OVERHANG_DEPTH = 1;
        private const int DEEP_OVERHANG_DEPTH = 2;
        private const int DEEP_OVERHANG_FROM_ROW = 0;

        private const int WALL_COUNT = 6;

        private const int FIRST_WALL_START = 8;
        private const int SECOND_WALL_START = 16;
        private const int THIRD_WALL_START = 24;
        private const int FOURTH_WALL_START = 32;
        private const int FIFTH_WALL_START = 42;
        private const int SIXTH_WALL_START = 54;
        private const int FIRST_WALL_HEIGHT = 1;
        private const int SECOND_WALL_HEIGHT = 2;
        private const int THIRD_WALL_HEIGHT = 3;
        private const int FOURTH_WALL_HEIGHT = 6;
        private const int FIFTH_WALL_HEIGHT = 14;
        private const int SIXTH_WALL_HEIGHT = 10;

        public bool IsOn(TerrainParams terrain)
        {
            return terrain.TestCourse != OFF;
        }

        public int SurfaceHeight(int column, int row, int naturalHeight, int padHeight)
        {
            bool isOnPad = column >= PAD_MIN_X && column <= PAD_MAX_X && math.abs(row) <= PAD_HALF_WIDTH_Z;

            if (isOnPad == false)
                return naturalHeight;

            return padHeight + WallHeightAt(column, row);
        }

        public bool IsOverhangBlock(int3 worldPosition, int padHeight)
        {
            bool isAtOverhangHeight = worldPosition.y == padHeight + OVERHANG_HEIGHT;
            bool isAlongWall = math.abs(worldPosition.z) <= WALL_HALF_WIDTH_Z;

            if (isAtOverhangHeight == false || isAlongWall == false)
                return false;

            int wallFace = WallStartAt(OVERHANG_WALL_INDEX);
            int depth = worldPosition.z >= DEEP_OVERHANG_FROM_ROW ? DEEP_OVERHANG_DEPTH : SHALLOW_OVERHANG_DEPTH;

            return worldPosition.x < wallFace && worldPosition.x >= wallFace - depth;
        }

        public bool IsPoolWater(int3 worldPosition, int padHeight)
        {
            bool isInPoolDepth = worldPosition.y <= padHeight && worldPosition.y > padHeight - POOL_DEPTH;

            return isInPoolDepth && IsOverPool(worldPosition);
        }

        public bool IsUpdraft(int3 worldPosition, int padHeight)
        {
            bool isAlongX = worldPosition.x >= UPDRAFT_MIN_X && worldPosition.x <= UPDRAFT_MAX_X;
            bool isAlongZ = worldPosition.z >= UPDRAFT_MIN_Z && worldPosition.z <= UPDRAFT_MAX_Z;
            bool isLowEnough = worldPosition.y <= padHeight + UPDRAFT_TOP;

            return isAlongX && isAlongZ && isLowEnough;
        }

        public bool IsPoolFloor(int3 worldPosition, int padHeight)
        {
            return worldPosition.y == padHeight - POOL_DEPTH && IsOverPool(worldPosition);
        }

        public bool IsJumpGap(int3 worldPosition, int padHeight)
        {
            bool isOverFloor = worldPosition.y > padHeight - JUMP_GAP_DEPTH && worldPosition.y <= padHeight;

            return isOverFloor && IsOverJumpGap(worldPosition);
        }

        public bool IsJumpGapFloor(int3 worldPosition, int padHeight)
        {
            return worldPosition.y == padHeight - JUMP_GAP_DEPTH && IsOverJumpGap(worldPosition);
        }

        private bool IsOverJumpGap(int3 worldPosition)
        {
            bool isAlongX = worldPosition.x >= JUMP_GAP_MIN_X && worldPosition.x <= JUMP_GAP_MAX_X;
            bool isAlongZ = worldPosition.z >= JUMP_GAP_MIN_Z && worldPosition.z <= JUMP_GAP_MAX_Z;

            return isAlongX && isAlongZ;
        }

        private bool IsOverPool(int3 worldPosition)
        {
            bool isAlongX = worldPosition.x >= POOL_MIN_X && worldPosition.x <= POOL_MAX_X;
            bool isAlongZ = worldPosition.z >= POOL_MIN_Z && worldPosition.z <= POOL_MAX_Z;

            return isAlongX && isAlongZ;
        }

        private int WallHeightAt(int column, int row)
        {
            if (math.abs(row) > WALL_HALF_WIDTH_Z)
                return 0;

            for (int index = 0; index < WALL_COUNT; index++)
            {
                bool isSteppedBack = index == STEPPED_WALL_INDEX && row >= STEPPED_FROM_ROW;
                int start = isSteppedBack ? WallStartAt(index) + 1 : WallStartAt(index);
                bool isInWall = column >= start && column < WallStartAt(index) + WALL_DEPTH_X;

                if (isInWall)
                    return WallHeightAt(index);
            }

            return 0;
        }

        private int WallStartAt(int index)
        {
            switch (index)
            {
                case 0:
                    return FIRST_WALL_START;
                case 1:
                    return SECOND_WALL_START;
                case 2:
                    return THIRD_WALL_START;
                case 3:
                    return FOURTH_WALL_START;
                case 4:
                    return FIFTH_WALL_START;
                case 5:
                    return SIXTH_WALL_START;
                default:
                    throw new System.IndexOutOfRangeException();
            }
}

        private int WallHeightAt(int index)
        {
            switch (index)
            {
                case 0:
                    return FIRST_WALL_HEIGHT;
                case 1:
                    return SECOND_WALL_HEIGHT;
                case 2:
                    return THIRD_WALL_HEIGHT;
                case 3:
                    return FOURTH_WALL_HEIGHT;
                case 4:
                    return FIFTH_WALL_HEIGHT;
                case 5:
                    return SIXTH_WALL_HEIGHT;
                default:
                    throw new System.IndexOutOfRangeException();
            }
        }
    }
}

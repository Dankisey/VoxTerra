using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>Геометрия граней блока: базис каждого из шести направлений и уровни затенения.</summary>
    /// <remarks>
    /// Через <c>switch</c>, а не таблицами: статический managed-массив в Burst-задании недоступен.
    /// Снаружи «вправо» и «вверх» базиса совпадают с экранными: обход углов (0,0)—(0,1)—(1,1)—(1,0) идёт
    /// по часовой стрелке, лицом по соглашению Unity. Перепутанный базис выворачивает мир наизнанку.
    /// </remarks>
    public static class ChunkFaces
    {
        public const int DIRECTION_COUNT = 6;

        public const int CORNER_COUNT = 4;

        public const int DARKEST_OCCLUSION_LEVEL = 0;

        public const int BRIGHTEST_OCCLUSION_LEVEL = 3;

        private const float OCCLUSION_DARKEST = 0.40f;
        private const float OCCLUSION_DARK = 0.55f;
        private const float OCCLUSION_DIM = 0.75f;
        private const float OCCLUSION_OPEN = 1f;

        public static void BasisOf(int direction, out int3 normal, out int3 right, out int3 up)
        {
            switch (direction)
            {
                case 0:
                    normal = new int3(1, 0, 0);
                    right = new int3(0, 0, 1);
                    up = new int3(0, 1, 0);

                    return;

                case 1:
                    normal = new int3(-1, 0, 0);
                    right = new int3(0, 0, -1);
                    up = new int3(0, 1, 0);

                    return;

                case 2:
                    normal = new int3(0, 1, 0);
                    right = new int3(1, 0, 0);
                    up = new int3(0, 0, 1);

                    return;

                case 3:
                    normal = new int3(0, -1, 0);
                    right = new int3(-1, 0, 0);
                    up = new int3(0, 0, 1);

                    return;

                case 4:
                    normal = new int3(0, 0, 1);
                    right = new int3(-1, 0, 0);
                    up = new int3(0, 1, 0);

                    return;

                default:
                    normal = new int3(0, 0, -1);
                    right = new int3(1, 0, 0);
                    up = new int3(0, 1, 0);

                    return;
            }
        }

        public static int RightStepOf(int corner)
        {
            return corner >> 1;
        }

        public static int UpStepOf(int corner)
        {
            return ((corner + 1) >> 1) & 1;
        }

        /// <summary>Уровень от 0 (глухой угол) до 3 (открытый).</summary>
        public static float OcclusionMultiplierOf(int level)
        {
            switch (level)
            {
                case 0:
                    return OCCLUSION_DARKEST;

                case 1:
                    return OCCLUSION_DARK;

                case 2:
                    return OCCLUSION_DIM;

                default:
                    return OCCLUSION_OPEN;
            }
        }
    }
}

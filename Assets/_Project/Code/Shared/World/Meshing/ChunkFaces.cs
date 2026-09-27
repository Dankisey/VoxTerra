using Unity.Mathematics;

namespace _Project.Code.Shared.World.Meshing
{
    /// <summary>
    /// Геометрия граней блока: базис каждого из шести направлений и уровни затенения.
    /// </summary>
    /// <remarks>
    /// Всё отдаётся через <c>switch</c>, а не таблицами: статический managed-массив
    /// в Burst-задании недоступен, а копировать шесть троек в нативный контейнер ради
    /// шести троек — лишний контейнер и лишний владелец памяти.
    ///
    /// Базис задан так, что при взгляде снаружи <see cref="Right"/> — это «вправо»,
    /// а <see cref="Up"/> — «вверх» на экране. Тогда обход углов в порядке
    /// (0,0) — (0,1) — (1,1) — (1,0) даёт обход по часовой стрелке, то есть лицевую грань
    /// по соглашению Unity. Перепутанный базис даёт мир, вывернутый наизнанку:
    /// снаружи он невидим, изнутри — сплошной.
    /// </remarks>
    public static class ChunkFaces
    {
        /// <summary>Число направлений граней у кубического блока.</summary>
        public const int DIRECTION_COUNT = 6;

        /// <summary>Число углов у квада грани.</summary>
        public const int CORNER_COUNT = 4;

        /// <summary>Наименьший уровень освещённости угла: глухой угол.</summary>
        public const int DARKEST_OCCLUSION_LEVEL = 0;

        /// <summary>Наибольший уровень освещённости угла: соседей нет, грань открыта.</summary>
        public const int BRIGHTEST_OCCLUSION_LEVEL = 3;

        private const float OCCLUSION_DARKEST = 0.40f;
        private const float OCCLUSION_DARK = 0.55f;
        private const float OCCLUSION_DIM = 0.75f;
        private const float OCCLUSION_OPEN = 1f;

        /// <summary>Нормаль, «вправо» и «вверх» для грани заданного направления.</summary>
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

        /// <summary>Смещение угла грани по оси «вправо»: 0 или 1.</summary>
        public static int RightStepOf(int corner)
        {
            return corner >> 1;
        }

        /// <summary>Смещение угла грани по оси «вверх»: 0 или 1.</summary>
        public static int UpStepOf(int corner)
        {
            return ((corner + 1) >> 1) & 1;
        }

        /// <summary>Множитель яркости для уровня затенения от 0 (глухой угол) до 3 (открытый).</summary>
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

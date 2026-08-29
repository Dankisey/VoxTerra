using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Грубая коробка тела персонажа: торс и голова. Нужна затем, чтобы кисть и клинок
    /// не заходили внутрь.
    /// </summary>
    /// <remarks>
    /// Это <b>не форма столкновений</b> и не имеет к ней отношения: та живёт в компоненте
    /// симуляции и решает, где персонаж пройдёт. Эта — только про картинку, и по ней
    /// проверяется, что меч не проходит сквозь голову.
    ///
    /// Числа сняты с моделей частей: торс 9 на 6 вокселей базовой кратности, голова 12 на 11.
    /// Меняешь пропорции персонажа — меняй и здесь; расхождение видно тестом мгновенно,
    /// потому что он гоняет по траектории сотни точек.
    ///
    /// Координаты — оси персонажа от ступней: X вправо, Y вверх, Z вперёд.
    /// </remarks>
    public static class CharacterBodyVolume
    {
        private const float TORSO_HALF_WIDTH = 0.281f;
        private const float TORSO_HALF_DEPTH = 0.188f;
        private const float TORSO_BOTTOM = 0.375f;
        private const float TORSO_TOP = 1.25f;

        private const float HEAD_HALF_WIDTH = 0.375f;
        private const float HEAD_HALF_DEPTH = 0.344f;
        private const float HEAD_TOP = 2f;

        /// <summary>Половина кубика кисти. С этим запасом проверяется её центр.</summary>
        public const float HAND_MARGIN = 0.125f;

        /// <summary>Половина толщины клинка. С этим запасом проверяется его отрезок.</summary>
        public const float BLADE_MARGIN = 0.02f;

        /// <summary>
        /// Насколько точка зашла внутрь тела. Ноль означает «снаружи».
        /// </summary>
        /// <param name="point">Точка в осях персонажа от ступней.</param>
        /// <param name="margin">Запас: половина габарита того, что проверяем.</param>
        /// <param name="scale">Масштаб персонажа: у мелкого и коробка мельче.</param>
        public static float Penetration(float3 point, float margin, float scale)
        {
            return math.max(
                PenetrationOfBox(point, TORSO_HALF_WIDTH, TORSO_HALF_DEPTH, TORSO_BOTTOM, TORSO_TOP, margin, scale),
                PenetrationOfBox(point, HEAD_HALF_WIDTH, HEAD_HALF_DEPTH, TORSO_TOP, HEAD_TOP, margin, scale));
        }

        /// <summary>
        /// Насколько отрезок зашёл внутрь тела. Проверяется весь клинок, а не его концы.
        /// </summary>
        /// <remarks>
        /// Концов мало: сквозь голову проходила именно середина клинка, а кисть и кончик
        /// при этом были снаружи.
        /// </remarks>
        public static float SegmentPenetration(float3 from, float3 to, float margin, float scale, int steps)
        {
            float worst = 0f;
            int count = math.max(steps, 1);

            for (int index = 0; index <= count; index++)
            {
                float t = (float)index / count;

                worst = math.max(worst, Penetration(math.lerp(from, to, t), margin, scale));
            }

            return worst;
        }

        /// <summary>Выталкивает точку из тела по кратчайшему направлению.</summary>
        public static float3 PushedOut(float3 point, float margin, float scale)
        {
            point = PushedOutOfBox(point, TORSO_HALF_WIDTH, TORSO_HALF_DEPTH, TORSO_BOTTOM, TORSO_TOP, margin, scale);

            return PushedOutOfBox(point, HEAD_HALF_WIDTH, HEAD_HALF_DEPTH, TORSO_TOP, HEAD_TOP, margin, scale);
        }

        private static float PenetrationOfBox(
            float3 point,
            float halfWidth,
            float halfDepth,
            float bottom,
            float top,
            float margin,
            float scale)
        {
            float x = halfWidth * scale + margin;
            float z = halfDepth * scale + margin;

            if (point.y < bottom * scale - margin || point.y > top * scale + margin)
                return 0f;

            float outX = math.abs(point.x) - x;
            float outZ = math.abs(point.z) - z;

            if (outX >= 0f || outZ >= 0f)
                return 0f;

            return math.min(-outX, -outZ);
        }

        private static float3 PushedOutOfBox(
            float3 point,
            float halfWidth,
            float halfDepth,
            float bottom,
            float top,
            float margin,
            float scale)
        {
            float x = halfWidth * scale + margin;
            float z = halfDepth * scale + margin;

            if (point.y < bottom * scale - margin || point.y > top * scale + margin)
                return point;

            float outX = math.abs(point.x) - x;
            float outZ = math.abs(point.z) - z;

            if (outX >= 0f || outZ >= 0f)
                return point;

            if (-outX <= -outZ)
            {
                point.x = point.x >= 0f ? x : -x;

                return point;
            }

            point.z = point.z >= 0f ? z : -z;

            return point;
        }
    }
}

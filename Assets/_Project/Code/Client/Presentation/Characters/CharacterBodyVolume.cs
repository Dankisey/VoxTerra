using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Грубая коробка тела — торс и голова, — чтобы кисть и клинок не заходили внутрь.</summary>
    /// <remarks>
    /// Не форма столкновений: та живёт в симуляции. Эта только про картинку. Числа сняты с моделей
    /// частей (торс 9×6 вокселей, голова 12×11); меняешь пропорции — меняй и здесь, тест увидит
    /// расхождение сразу. Оси персонажа от ступней: X вправо, Y вверх, Z вперёд.
    /// </remarks>
    public static class CharacterBodyVolume
    {
        /// <summary>Половина кубика кисти. С этим запасом проверяется её центр.</summary>
        public const float HAND_MARGIN = 0.125f;

        /// <summary>Половина толщины клинка. С этим запасом проверяется его отрезок.</summary>
        public const float BLADE_MARGIN = 0.02f;

        private const float OUTSIDE = 0f;
        private const int MIN_SEGMENT_STEPS = 1;

        private static readonly BodyBox Torso = new BodyBox(0.281f, 0.188f, 0.5f, 1.25f);
        private static readonly BodyBox Head = new BodyBox(0.375f, 0.344f, 1.25f, 2f);

        /// <summary>Насколько точка зашла внутрь тела. Ноль — снаружи.</summary>
        /// <param name="margin">Запас: половина габарита того, что проверяем.</param>
        /// <param name="scale">Масштаб персонажа: у мелкого и коробка мельче.</param>
        public static float Penetration(float3 point, float margin, float scale)
        {
            float intoTorso = Torso.PenetrationOf(point, margin, scale);
            float intoHead = Head.PenetrationOf(point, margin, scale);

            return math.max(intoTorso, intoHead);
        }

        /// <summary>Насколько отрезок зашёл внутрь тела. Проверяется весь, а не концы.</summary>
        /// <remarks>Сквозь голову проходила именно середина клинка, пока кисть и кончик были снаружи.</remarks>
        public static float SegmentPenetration(float3 from, float3 to, float margin, float scale, int steps)
        {
            float worst = OUTSIDE;
            int count = math.max(steps, MIN_SEGMENT_STEPS);

            for (int index = 0; index <= count; index++)
            {
                float t = (float)index / count;
                float3 point = math.lerp(from, to, t);

                worst = math.max(worst, Penetration(point, margin, scale));
            }

            return worst;
        }

        /// <summary>Выталкивает точку из тела по кратчайшему направлению.</summary>
        public static float3 PushedOut(float3 point, float margin, float scale)
        {
            float3 outOfTorso = Torso.PushedOut(point, margin, scale);

            return Head.PushedOut(outOfTorso, margin, scale);
        }

        private readonly struct BodyBox
        {
            private readonly float _halfWidth;
            private readonly float _halfDepth;
            private readonly float _bottom;
            private readonly float _top;

            public BodyBox(float halfWidth, float halfDepth, float bottom, float top)
            {
                _halfWidth = halfWidth;
                _halfDepth = halfDepth;
                _bottom = bottom;
                _top = top;
            }

            public float PenetrationOf(float3 point, float margin, float scale)
            {
                if (TryMeasureInside(point, margin, scale, out float outX, out float outZ, out _, out _) == false)
                    return OUTSIDE;

                return math.min(-outX, -outZ);
            }

            public float3 PushedOut(float3 point, float margin, float scale)
            {
                if (TryMeasureInside(point, margin, scale, out float outX, out float outZ, out float x, out float z) == false)
                    return point;

                bool isCloserToSide = -outX <= -outZ;

                if (isCloserToSide)
                {
                    point.x = point.x >= 0f ? x : -x;

                    return point;
                }

                point.z = point.z >= 0f ? z : -z;

                return point;
            }

            /// <summary>Находится ли точка внутри коробки с запасом, и насколько далеко она от боков.</summary>
            private bool TryMeasureInside(
                float3 point,
                float margin,
                float scale,
                out float outX,
                out float outZ,
                out float x,
                out float z
            )
            {
                x = _halfWidth * scale + margin;
                z = _halfDepth * scale + margin;
                outX = math.abs(point.x) - x;
                outZ = math.abs(point.z) - z;

                bool isOutsideHeight = point.y < _bottom * scale - margin || point.y > _top * scale + margin;

                if (isOutsideHeight)
                    return false;

                bool isBesideTheBox = outX >= 0f || outZ >= 0f;

                return isBesideTheBox == false;
            }
        }
    }
}

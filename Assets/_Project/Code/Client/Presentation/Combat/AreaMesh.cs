using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Меш боевой области из кубиков: облако дыма и кольцо ловушки.</summary>
    /// <remarks>
    /// Кубики, а не мягкий цилиндр: в воксельном мире он читается эффектом из другой игры.
    /// В вершинах только разброс яркости — цвет и прозрачность приходят оттенком материала,
    /// им же область гасят, не пересобирая меш.
    /// </remarks>
    public static class AreaMesh
    {
        private const float MIN_BRIGHTNESS = 0.55f;
        private const float MAX_BRIGHTNESS = 1f;
        private const float MIN_CLOUD_CUBE_SCALE = 0.6f;
        private const float CLOUD_CUBE_SCALE_SPREAD = 0.8f;
        private const float HALF = 0.5f;
        private const float FULL_TURN = Mathf.PI * 2f;
        private const uint RING_SEED = 1u;

        /// <summary>Сколько высоты зоны занимает кольцо: оно лежит на земле, а не стоит стеной.</summary>
        private const float RING_HEIGHT_SHARE = 0.08f;

        private const int ANGLE_CHANNEL = 1;
        private const int DISTANCE_CHANNEL = 2;
        private const int LEVEL_CHANNEL = 3;
        private const int SIZE_CHANNEL = 4;
        private const int BRIGHTNESS_CHANNEL = 5;

        /// <remarks>
        /// Плотнее к середине, чтобы у облака было ядро. По высоте не выходит за зону:
        /// дым обязан накрывать ровно то, что накрывает механика.
        /// </remarks>
        public static Mesh Cloud(float radius, float height, float cubeSize, int cubeCount, uint seed)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(cubeCount);
            float halfCube = cubeSize * HALF;
            float maxDistance = Mathf.Max(0f, radius - halfCube);
            float maxLevel = Mathf.Max(0f, height - cubeSize);

            for (int index = 0; index < cubeCount; index++)
            {
                float angle = SeededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
                float distance = Mathf.Sqrt(SeededFraction.Of(seed, index, DISTANCE_CHANNEL)) * maxDistance;
                float level = SeededFraction.Of(seed, index, LEVEL_CHANNEL) * maxLevel;
                float scale = MIN_CLOUD_CUBE_SCALE + SeededFraction.Of(seed, index, SIZE_CHANNEL) * CLOUD_CUBE_SCALE_SPREAD;

                Vector3 center = new Vector3(
                    Mathf.Cos(angle) * distance,
                    level + halfCube,
                    Mathf.Sin(angle) * distance
                );

                builder.AddCube(center, cubeSize * scale, ShadeOf(seed, index));
            }

            return builder.Build("AreaCloud");
        }

        /// <remarks>
        /// Ловушке нужна граница, а не заливка: игрок должен видеть, куда не наступать,
        /// и видеть это сквозь собственные ноги.
        /// </remarks>
        public static Mesh Ring(float radius, float cubeSize, int cubeCount)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(cubeCount);
            float level = cubeSize * RING_HEIGHT_SHARE;

            for (int index = 0; index < cubeCount; index++)
            {
                float angle = index / (float)cubeCount * FULL_TURN;

                Vector3 center = new Vector3(
                    Mathf.Cos(angle) * radius,
                    level,
                    Mathf.Sin(angle) * radius
                );

                builder.AddCube(center, cubeSize, ShadeOf(RING_SEED, index));
            }

            return builder.Build("AreaRing");
        }

        private static Color ShadeOf(uint seed, int index)
        {
            float brightness = Mathf.Lerp(MIN_BRIGHTNESS, MAX_BRIGHTNESS, SeededFraction.Of(seed, index, BRIGHTNESS_CHANNEL));

            return new Color(brightness, brightness, brightness, 1f);
        }
    }
}

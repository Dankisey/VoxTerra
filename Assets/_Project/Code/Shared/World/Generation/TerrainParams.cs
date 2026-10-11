using System;

namespace _Project.Code.Shared.World.Generation
{
    /// <remarks>
    /// Blittable сознательно: структура едет по сети целиком и попадает в задание генерации,
    /// а <c>ScriptableObject</c> в job не передать. Масштабы лучше держать степенями двойки:
    /// умножение на них точно, без потери младших бит.
    /// </remarks>
    [Serializable]
    public struct TerrainParams
    {
        public int SeaLevel;

        /// <summary>Середина диапазона рельефа.</summary>
        public int BaseHeight;

        /// <summary>Отклонение рельефа от базовой высоты в обе стороны.</summary>
        public int Amplitude;

        /// <summary>Высота коренной породы: на этих слоях всегда камень, из мира не выпасть.</summary>
        public int BedrockHeight;

        public int SoilDepth;

        public int Octaves;

        /// <summary>Во сколько раз растёт частота каждой следующей октавы.</summary>
        public float Lacunarity;

        /// <summary>Во сколько раз падает вклад каждой следующей октавы.</summary>
        public float Gain;

        /// <summary>Масштаб координат рельефа: чем меньше, тем шире холмы.</summary>
        public float TerrainScale;

        /// <summary>Число октав шума пещер. Меньше, чем у рельефа: ходы не должны рассыпаться в крошку.</summary>
        public int CaveOctaves;

        public float CaveScale;

        /// <summary>Без сжатия вертикали шум даёт шарообразные пузыри, а нужны ходы, по которым можно идти.</summary>
        public float CaveVerticalSquash;

        /// <summary>Доля шума, выше которой блок вырезается в пустоту.</summary>
        public float CaveThreshold;

        public int CaveMinY;

        public int CaveSurfaceMargin;

        /// <summary>Отладочный полигон у точки появления: <see cref="Generation.TestCourse.ON"/> или <see cref="Generation.TestCourse.OFF"/>.</summary>
        /// <remarks>Число, а не bool: структура едет по сети и в задание генерации без особых правил для bool.</remarks>
        public int TestCourse;

        /// <remarks>Тесты берут эти значения, а не ассет: иначе они проверяли бы файл настроек, а не алгоритм.</remarks>
        public static TerrainParams Default => new TerrainParams
        {
            SeaLevel = 64,
            BaseHeight = 72,
            Amplitude = 40,
            BedrockHeight = 1,
            SoilDepth = 3,
            Octaves = 4,
            Lacunarity = 2f,
            Gain = 0.5f,
            TerrainScale = 1f / 256f,
            CaveOctaves = 3,
            CaveScale = 1f / 64f,
            CaveVerticalSquash = 2f,
            CaveThreshold = 0.55f,
            CaveMinY = 4,
            CaveSurfaceMargin = 4,
            TestCourse = Generation.TestCourse.OFF
        };
    }
}

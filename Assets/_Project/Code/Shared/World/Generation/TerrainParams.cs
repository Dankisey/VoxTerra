using System;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Числа, задающие форму рельефа: высоты, октавы шума и параметры пещер.
    /// </summary>
    /// <remarks>
    /// Структура простая и blittable сознательно: она едет по сети целиком и попадает
    /// внутрь задания генерации, а <c>ScriptableObject</c> в job не передать.
    ///
    /// <b>Эти числа обязаны совпадать у сервера и клиента бит в бит</b> (инвариант 4).
    /// Поэтому источник у них ровно один — ассет на сервере, — а клиент получает их
    /// сообщением вместе с сидом и своего ассета не читает никогда. Ассет, лежащий у обоих,
    /// рано или поздно разойдётся, и выглядеть это будет как дырка в земле у одного игрока
    /// и стена у другого.
    ///
    /// Масштабы (<see cref="TerrainScale"/>, <see cref="CaveScale"/>) лучше держать степенями
    /// двойки: умножение на них точно, без потери младших бит. Это не требование
    /// корректности — числа всё равно одинаковы у обеих сторон, — а запас прочности.
    /// </remarks>
    [Serializable]
    public struct TerrainParams
    {
        /// <summary>Уровень моря. Абсолютное число, а не доля от высоты мира.</summary>
        public int SeaLevel;

        /// <summary>Середина диапазона рельефа.</summary>
        public int BaseHeight;

        /// <summary>Отклонение рельефа от базовой высоты в обе стороны.</summary>
        public int Amplitude;

        /// <summary>Высота коренной породы: на этих слоях всегда камень, из мира не выпасть.</summary>
        public int BedrockHeight;

        /// <summary>Толщина слоя земли под травой.</summary>
        public int SoilDepth;

        /// <summary>Число октав шума рельефа.</summary>
        public int Octaves;

        /// <summary>Во сколько раз растёт частота каждой следующей октавы.</summary>
        public float Lacunarity;

        /// <summary>Во сколько раз падает вклад каждой следующей октавы.</summary>
        public float Gain;

        /// <summary>Масштаб координат рельефа: чем меньше, тем шире холмы.</summary>
        public float TerrainScale;

        /// <summary>Число октав шума пещер. Меньше, чем у рельефа: ходы не должны рассыпаться в крошку.</summary>
        public int CaveOctaves;

        /// <summary>Масштаб координат пещер.</summary>
        public float CaveScale;

        /// <summary>
        /// Во сколько раз сжата вертикаль пещер. Без сжатия шум даёт шарообразные пузыри,
        /// а нужны ходы, по которым можно идти.
        /// </summary>
        public float CaveVerticalSquash;

        /// <summary>Доля шума, выше которой блок вырезается в пустоту.</summary>
        public float CaveThreshold;

        /// <summary>Ниже этой высоты пещер нет: под ней коренная порода и её окрестности.</summary>
        public int CaveMinY;

        /// <summary>Запас под поверхностью, в который пещеры не заходят, чтобы не вскрывать склоны дырами.</summary>
        public int CaveSurfaceMargin;

        /// <summary>Отладочный полигон у точки появления: <see cref="Generation.TestCourse.ON"/> или <see cref="Generation.TestCourse.OFF"/>.</summary>
        /// <remarks>Число, а не bool: структура едет по сети и в задание генерации без особых правил для bool.</remarks>
        public int TestCourse;

        /// <summary>
        /// Значения, с которых начинали. Ими же заполняется новый ассет настроек, и ровно
        /// их задают тесты — читать ассет тест не имеет права, иначе он проверял бы файл
        /// в <c>Settings/</c>, а не алгоритм генерации.
        /// </summary>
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

using _Project.Code.Shared.Randomness;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>
    /// Форма рельефа: высота поверхности в точке, тип блока в колонне и пещеры.
    /// </summary>
    /// <remarks>
    /// Всё здесь — публичные статические функции без состояния, и это требование, а не стиль:
    /// высота поверхности нужна вне задания генерации (сервер ставит игрока на землю,
    /// не генерируя ради этого целый чанк), а тесты должны звать её напрямую.
    ///
    /// Числа рельефа приходят параметром <see cref="TerrainParams"/>, а не лежат константами:
    /// их крутят из инспектора на сервере, и клиент получает их по сети. Константами
    /// остались только величины, от которых зависит сам алгоритм, а не его настройка.
    ///
    /// Инвариант 4 из <c>CLAUDE.md</c> здесь не рекомендация, а условие работоспособности:
    /// разошлись на один бит — и у игрока дырка в земле. Поэтому в этом файле нет
    /// <c>sin</c>, <c>cos</c>, <c>pow</c>, <c>exp</c>, нет <c>math.normalize</c> (внутри него
    /// прячется <c>rsqrt</c>) и нет никакого <c>Random</c>. Сид входит в вычисление через
    /// целочисленный хэш, а не прибавлением к координате: иначе соседние сиды дали бы
    /// почти одинаковый мир.
    ///
    /// Параметры рельефа — абсолютные числа и не выводятся из высоты мира: только так
    /// потолок можно поднять, не перегенерировав существующие сиды.
    /// </remarks>
    public static class TerrainShape
    {
        /// <summary>
        /// Версия генератора. Едет по сети вместе с сидом; расхождение версий обязано рвать
        /// соединение с явной ошибкой, а не давать двум игрокам разный мир.
        /// Меняется при любой правке, меняющей результат генерации.
        /// </summary>
        /// <remarks>
        /// Правка чисел в <see cref="TerrainParams"/> версию не поднимает: параметры теперь
        /// часть сообщения о сиде, и обе стороны считают по одним и тем же. Версия отвечает
        /// за смену самого алгоритма.
        /// </remarks>
        public const int GENERATOR_VERSION = 5;

        /// <summary>Размах смещения, которое даёт сид. Целое, чтобы перевод в float был точным.</summary>
        private const uint SEED_OFFSET_SPAN = 8192u;

        /// <summary>Нечётная константа золотого сечения: разводит оси смещения от одного сида.</summary>
        private const uint SEED_AXIS_SALT = 0x9E3779B9u;

        /// <summary>Вторая соль: разводит смещение пещер и смещение рельефа.</summary>
        private const uint SEED_CAVE_SALT = 0x85EBCA6Bu;

        /// <summary>Наибольшая допустимая высота поверхности: над ней обязан оставаться воздух.</summary>
        private const int MAX_SURFACE_HEIGHT = WorldConstants.WORLD_HEIGHT_BLOCKS - 2;

        /// <summary>Смещение координат рельефа, полученное из сида.</summary>
        public static float2 SeedOffset(int seed)
        {
            uint x = IntegerHash.Mix((uint)seed) % SEED_OFFSET_SPAN;
            uint z = IntegerHash.Mix((uint)seed ^ SEED_AXIS_SALT) % SEED_OFFSET_SPAN;

            return new float2(x, z);
        }

        /// <summary>Смещение координат пещер. Своё, чтобы ходы не повторяли рисунок гор.</summary>
        public static float3 CaveSeedOffset(int seed)
        {
            uint x = IntegerHash.Mix((uint)seed ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint y = IntegerHash.Mix(IntegerHash.Mix((uint)seed) ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint z = IntegerHash.Mix((uint)seed ^ SEED_AXIS_SALT ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;

            return new float3(x, y, z);
        }

        /// <summary>
        /// Сложение октав симплекс-шума. Написано своё, потому что готовые библиотеки шума
        /// либо не переносятся в Burst, либо не дают гарантий по округлению.
        /// </summary>
        public static float Fbm(float2 position, int octaves, float lacunarity, float gain)
        {
            float sum = 0f;
            float amplitude = 1f;
            float frequency = 1f;
            float normalization = 0f;

            for (int octave = 0; octave < octaves; octave++)
            {
                sum += amplitude * noise.snoise(position * frequency);
                normalization += amplitude;
                amplitude *= gain;
                frequency *= lacunarity;
            }

            return sum / normalization;
        }

        /// <summary>Трёхмерное сложение октав: тот же алгоритм, но для пещер.</summary>
        public static float Fbm(float3 position, int octaves, float lacunarity, float gain)
        {
            float sum = 0f;
            float amplitude = 1f;
            float frequency = 1f;
            float normalization = 0f;

            for (int octave = 0; octave < octaves; octave++)
            {
                sum += amplitude * noise.snoise(position * frequency);
                normalization += amplitude;
                amplitude *= gain;
                frequency *= lacunarity;
            }

            return sum / normalization;
        }

        /// <summary>Высота верхнего непрозрачного блока в колонне.</summary>
        public static int SurfaceHeight(float2 worldXZ, int seed, TerrainParams terrain)
        {
            int naturalHeight = NaturalSurfaceHeight(worldXZ, seed, terrain);

            if (TestCourse.IsOn(terrain) == false)
                return naturalHeight;

            int padHeight = TestCoursePadHeight(seed, terrain);
            int column = (int)math.floor(worldXZ.x);
            int row = (int)math.floor(worldXZ.y);
            int courseHeight = TestCourse.SurfaceHeight(column, row, naturalHeight, padHeight);

            return math.clamp(courseHeight, terrain.BedrockHeight, MAX_SURFACE_HEIGHT);
        }

        /// <summary>Высота площадки отладочного полигона: поверхность в начале координат без полигона.</summary>
        public static int TestCoursePadHeight(int seed, TerrainParams terrain)
        {
            return NaturalSurfaceHeight(float2.zero, seed, terrain);
        }

        private static int NaturalSurfaceHeight(float2 worldXZ, int seed, TerrainParams terrain)
        {
            float2 samplePosition = (worldXZ + SeedOffset(seed)) * terrain.TerrainScale;
            float shaped = Fbm(samplePosition, terrain.Octaves, terrain.Lacunarity, terrain.Gain);
            int height = terrain.BaseHeight + (int)math.round(shaped * terrain.Amplitude);

            return math.clamp(height, terrain.BedrockHeight, MAX_SURFACE_HEIGHT);
        }

        /// <summary>
        /// Тип блока на заданной высоте колонны с заданной поверхностью, до вырезания пещер.
        /// </summary>
        /// <remarks>
        /// Вода занимает промежуток <b>от поверхности до уровня моря</b>, и только его.
        /// Правило «весь воздух ниже уровня моря — вода» использовать нельзя: оно затопит
        /// все пещеры под морем, а чтобы этого избежать, пришлось бы искать у полости выход
        /// наружу — обход по всему миру, который не считается локально по чанку. Сухие
        /// пещеры под морем — принятая цена.
        ///
        /// Поверхность на уровне моря и ниже — песок, а не трава: тогда берег читается сам,
        /// без отдельного правила про пляжи.
        /// </remarks>
        public static BlockType BlockAt(int worldY, int surfaceHeight, TerrainParams terrain)
        {
            if (worldY < terrain.BedrockHeight)
                return BlockType.Stone;

            if (worldY > surfaceHeight)
                return worldY <= terrain.SeaLevel ? BlockType.Water : BlockType.Air;

            if (worldY == surfaceHeight)
                return surfaceHeight <= terrain.SeaLevel ? BlockType.Sand : BlockType.Grass;

            if (worldY < surfaceHeight - terrain.SoilDepth)
                return BlockType.Stone;

            return BlockType.Dirt;
        }

        /// <summary>
        /// Вырезается ли блок в пустоту пещерой.
        /// </summary>
        /// <remarks>
        /// Диапазон ограничен с обеих сторон намеренно: снизу — чтобы не дырявить коренную
        /// породу, сверху — чтобы пещеры не вскрывали склоны дырами, из которых видно небо
        /// изнутри горы. Вода в этот диапазон не попадает по построению: она лежит выше
        /// поверхности, а пещеры — заведомо ниже.
        /// </remarks>
        public static bool IsCaveAt(int3 worldPosition, int surfaceHeight, int seed, TerrainParams terrain)
        {
            if (worldPosition.y < terrain.CaveMinY)
                return false;

            if (worldPosition.y > surfaceHeight - terrain.CaveSurfaceMargin)
                return false;

            float3 offset = CaveSeedOffset(seed);
            float3 sample = new float3(
                (worldPosition.x + offset.x) * terrain.CaveScale,
                (worldPosition.y + offset.y) * terrain.CaveScale * terrain.CaveVerticalSquash,
                (worldPosition.z + offset.z) * terrain.CaveScale
            );

            return Fbm(sample, terrain.CaveOctaves, terrain.Lacunarity, terrain.Gain) > terrain.CaveThreshold;
        }
    }
}

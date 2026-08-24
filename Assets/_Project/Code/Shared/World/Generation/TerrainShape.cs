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
        public const int GENERATOR_VERSION = 2;

        /// <summary>Число октав шума рельефа.</summary>
        public const int OCTAVES = 4;

        /// <summary>Во сколько раз растёт частота каждой следующей октавы.</summary>
        public const float LACUNARITY = 2f;

        /// <summary>Во сколько раз падает вклад каждой следующей октавы.</summary>
        public const float GAIN = 0.5f;

        /// <summary>Масштаб координат рельефа: степень двойки, чтобы умножение было точным.</summary>
        public const float TERRAIN_SCALE = 1f / 256f;

        /// <summary>Толщина слоя земли под травой.</summary>
        public const int SOIL_DEPTH = 3;

        /// <summary>Число октав шума пещер. Меньше, чем у рельефа: ходы не должны рассыпаться в крошку.</summary>
        public const int CAVE_OCTAVES = 3;

        /// <summary>Масштаб координат пещер: степень двойки, чтобы умножение было точным.</summary>
        public const float CAVE_SCALE = 1f / 64f;

        /// <summary>
        /// Во сколько раз сжата вертикаль пещер. Без сжатия шум даёт шарообразные пузыри,
        /// а нужны ходы, по которым можно идти.
        /// </summary>
        public const float CAVE_VERTICAL_SQUASH = 2f;

        /// <summary>Доля шума, выше которой блок вырезается в пустоту.</summary>
        public const float CAVE_THRESHOLD = 0.55f;

        /// <summary>Ниже этой высоты пещер нет: под ней коренная порода и её окрестности.</summary>
        public const int CAVE_MIN_Y = 4;

        /// <summary>Запас под поверхностью, в который пещеры не заходят, чтобы не вскрывать склоны дырами.</summary>
        public const int CAVE_SURFACE_MARGIN = 4;

        /// <summary>Размах смещения, которое даёт сид. Целое, чтобы перевод в float был точным.</summary>
        private const uint SEED_OFFSET_SPAN = 8192u;

        /// <summary>Нечётная константа золотого сечения: разводит оси смещения от одного сида.</summary>
        private const uint SEED_AXIS_SALT = 0x9E3779B9u;

        /// <summary>Вторая соль: разводит смещение пещер и смещение рельефа.</summary>
        private const uint SEED_CAVE_SALT = 0x85EBCA6Bu;

        /// <summary>Наибольшая допустимая высота поверхности: над ней обязан оставаться воздух.</summary>
        private const int MAX_SURFACE_HEIGHT = WorldConstants.WORLD_HEIGHT_BLOCKS - 2;

        /// <summary>
        /// Целочисленный хэш. Даёт от сида несвязанное смещение вместо близкого.
        /// </summary>
        public static uint Hash(uint value)
        {
            value ^= value >> 16;
            value *= 0x7FEB352Du;
            value ^= value >> 15;
            value *= 0x846CA68Bu;
            value ^= value >> 16;

            return value;
        }

        /// <summary>Смещение координат рельефа, полученное из сида.</summary>
        public static float2 SeedOffset(int seed)
        {
            uint x = Hash((uint)seed) % SEED_OFFSET_SPAN;
            uint z = Hash((uint)seed ^ SEED_AXIS_SALT) % SEED_OFFSET_SPAN;

            return new float2(x, z);
        }

        /// <summary>Смещение координат пещер. Своё, чтобы ходы не повторяли рисунок гор.</summary>
        public static float3 CaveSeedOffset(int seed)
        {
            uint x = Hash((uint)seed ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint y = Hash(Hash((uint)seed) ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint z = Hash((uint)seed ^ SEED_AXIS_SALT ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;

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
        public static int SurfaceHeight(float2 worldXZ, int seed)
        {
            float2 samplePosition = (worldXZ + SeedOffset(seed)) * TERRAIN_SCALE;
            float shaped = Fbm(samplePosition, OCTAVES, LACUNARITY, GAIN);
            int height = WorldConstants.TERRAIN_BASE_HEIGHT + (int)math.round(shaped * WorldConstants.TERRAIN_AMPLITUDE);

            return math.clamp(height, WorldConstants.BEDROCK_HEIGHT, MAX_SURFACE_HEIGHT);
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
        public static BlockType BlockAt(int worldY, int surfaceHeight)
        {
            if (worldY < WorldConstants.BEDROCK_HEIGHT)
                return BlockType.Stone;

            if (worldY > surfaceHeight)
                return worldY <= WorldConstants.SEA_LEVEL ? BlockType.Water : BlockType.Air;

            if (worldY == surfaceHeight)
                return surfaceHeight <= WorldConstants.SEA_LEVEL ? BlockType.Sand : BlockType.Grass;

            if (worldY < surfaceHeight - SOIL_DEPTH)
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
        public static bool IsCaveAt(int3 worldPosition, int surfaceHeight, int seed)
        {
            if (worldPosition.y < CAVE_MIN_Y)
                return false;

            if (worldPosition.y > surfaceHeight - CAVE_SURFACE_MARGIN)
                return false;

            float3 offset = CaveSeedOffset(seed);
            float3 sample = new float3(
                (worldPosition.x + offset.x) * CAVE_SCALE,
                (worldPosition.y + offset.y) * CAVE_SCALE * CAVE_VERTICAL_SQUASH,
                (worldPosition.z + offset.z) * CAVE_SCALE);

            return Fbm(sample, CAVE_OCTAVES, LACUNARITY, GAIN) > CAVE_THRESHOLD;
        }
    }
}

using _Project.Code.Shared.Randomness;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{
    /// <summary>Форма рельефа: высота поверхности в точке, тип блока в колонне и пещеры.</summary>
    /// <remarks>
    /// Здесь нет <c>sin</c>, <c>cos</c>, <c>pow</c>, <c>exp</c>, <c>math.normalize</c> (прячет <c>rsqrt</c>) и <c>Random</c>:
    /// расхождение в один бит — дырка в земле у игрока. Сид входит через целочисленный хэш, а не прибавлением
    /// к координате: иначе соседние сиды дали бы почти одинаковый мир.
    /// </remarks>
    public static class TerrainShape
    {
        /// <summary>Меняется при любой правке алгоритма, меняющей результат генерации.</summary>
        /// <remarks>Правка чисел <see cref="TerrainParams"/> версию не поднимает: параметры едут вместе с сидом.</remarks>
        public const int GENERATOR_VERSION = 8;

        /// <summary>Целое, чтобы перевод в float был точным.</summary>
        private const uint SEED_OFFSET_SPAN = 8192u;

        /// <summary>Нечётная константа золотого сечения: разводит оси смещения от одного сида.</summary>
        private const uint SEED_AXIS_SALT = 0x9E3779B9u;

        /// <summary>Вторая соль: разводит смещение пещер и смещение рельефа.</summary>
        private const uint SEED_CAVE_SALT = 0x85EBCA6Bu;

        /// <summary>Над поверхностью обязан оставаться воздух.</summary>
        private const int MAX_SURFACE_HEIGHT = WorldConstants.WORLD_HEIGHT_BLOCKS - 2;

        public static float2 SeedOffset(int seed)
        {
            uint x = IntegerHash.Mix((uint)seed) % SEED_OFFSET_SPAN;
            uint z = IntegerHash.Mix((uint)seed ^ SEED_AXIS_SALT) % SEED_OFFSET_SPAN;

            return new float2(x, z);
        }

        /// <summary>Своё смещение, чтобы ходы не повторяли рисунок гор.</summary>
        public static float3 CaveSeedOffset(int seed)
        {
            uint x = IntegerHash.Mix((uint)seed ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint y = IntegerHash.Mix(IntegerHash.Mix((uint)seed) ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint z = IntegerHash.Mix((uint)seed ^ SEED_AXIS_SALT ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;

            return new float3(x, y, z);
        }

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

        /// <summary>До вырезания пещер.</summary>
        /// <remarks>Поверхность на уровне моря и ниже — песок: берег читается сам, без правила про пляжи.</remarks>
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

        /// <remarks>
        /// Снизу диапазон не дырявит коренную породу, сверху — не вскрывает склоны дырами в небо.
        /// Воды в нём нет по построению: она лежит выше поверхности.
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

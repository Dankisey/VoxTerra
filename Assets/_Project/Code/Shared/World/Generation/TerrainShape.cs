using _Project.Code.Shared.Randomness;
using Unity.Mathematics;

namespace _Project.Code.Shared.World.Generation
{

    public readonly struct TerrainShape
    {

        public const int GENERATOR_VERSION = 8;

        private const uint SEED_OFFSET_SPAN = 8192u;

        private const uint SEED_AXIS_SALT = 0x9E3779B9u;

        private const uint SEED_CAVE_SALT = 0x85EBCA6Bu;

        private const int MAX_SURFACE_HEIGHT = WorldConstants.WORLD_HEIGHT_BLOCKS - 2;

        public float2 SeedOffset(int seed)
        {
            uint x = default(IntegerHash).Mix((uint)seed) % SEED_OFFSET_SPAN;
            uint z = default(IntegerHash).Mix((uint)seed ^ SEED_AXIS_SALT) % SEED_OFFSET_SPAN;

            return new float2(x, z);
        }

        public float3 CaveSeedOffset(int seed)
        {
            uint x = default(IntegerHash).Mix((uint)seed ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint y = default(IntegerHash).Mix(default(IntegerHash).Mix((uint)seed) ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;
            uint z = default(IntegerHash).Mix((uint)seed ^ SEED_AXIS_SALT ^ SEED_CAVE_SALT) % SEED_OFFSET_SPAN;

            return new float3(x, y, z);
        }

        public float Fbm(float2 position, int octaves, float lacunarity, float gain)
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

        public float Fbm(float3 position, int octaves, float lacunarity, float gain)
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

        public int SurfaceHeight(float2 worldXZ, int seed, TerrainParams terrain)
        {
            int naturalHeight = NaturalSurfaceHeight(worldXZ, seed, terrain);

            if (default(TestCourse).IsOn(terrain) == false)
                return naturalHeight;

            int padHeight = TestCoursePadHeight(seed, terrain);
            int column = (int)math.floor(worldXZ.x);
            int row = (int)math.floor(worldXZ.y);
            int courseHeight = default(TestCourse).SurfaceHeight(column, row, naturalHeight, padHeight);

            return math.clamp(courseHeight, terrain.BedrockHeight, MAX_SURFACE_HEIGHT);
        }

        public int TestCoursePadHeight(int seed, TerrainParams terrain)
        {
            return NaturalSurfaceHeight(float2.zero, seed, terrain);
        }

        private int NaturalSurfaceHeight(float2 worldXZ, int seed, TerrainParams terrain)
        {
            float2 samplePosition = (worldXZ + SeedOffset(seed)) * terrain.TerrainScale;
            float shaped = Fbm(samplePosition, terrain.Octaves, terrain.Lacunarity, terrain.Gain);
            int height = terrain.BaseHeight + (int)math.round(shaped * terrain.Amplitude);

            return math.clamp(height, terrain.BedrockHeight, MAX_SURFACE_HEIGHT);
        }

        public BlockType BlockAt(int worldY, int surfaceHeight, TerrainParams terrain)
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

        public bool IsCaveAt(int3 worldPosition, int surfaceHeight, int seed, TerrainParams terrain)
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

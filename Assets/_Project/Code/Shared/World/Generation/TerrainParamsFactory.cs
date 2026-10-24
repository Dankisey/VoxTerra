namespace _Project.Code.Shared.World.Generation
{
    public sealed class TerrainParamsFactory
    {
        public TerrainParams Create()
        {
            return new TerrainParams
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
}

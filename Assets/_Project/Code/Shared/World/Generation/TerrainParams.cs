using System;

namespace _Project.Code.Shared.World.Generation
{

    [Serializable]
    public struct TerrainParams
    {
        public int SeaLevel;

        public int BaseHeight;

        public int Amplitude;

        public int BedrockHeight;

        public int SoilDepth;

        public int Octaves;

        public float Lacunarity;

        public float Gain;

        public float TerrainScale;

        public int CaveOctaves;

        public float CaveScale;

        public float CaveVerticalSquash;

        public float CaveThreshold;

        public int CaveMinY;

        public int CaveSurfaceMargin;

        public int TestCourse;
    }
}

using _Project.Code.Shared.World.Generation;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    public readonly struct WorldSeedMessage : IBroadcast
    {
        public readonly int Seed;
        public readonly int GeneratorVersion;
        public readonly TerrainParams Terrain;

        public WorldSeedMessage(int seed, int generatorVersion, TerrainParams terrain)
        {
            Seed = seed;
            GeneratorVersion = generatorVersion;
            Terrain = terrain;
        }
    }
}

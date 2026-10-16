using _Project.Code.Shared.World.Generation;
using FishNet.Broadcast;

namespace _Project.Code.Shared.Net.Messages
{
    /// <remarks>
    /// Обязано доехать до того, как клиент сгенерирует хоть один чанк, — иначе часть мира
    /// будет посчитана от чужих чисел.
    /// </remarks>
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

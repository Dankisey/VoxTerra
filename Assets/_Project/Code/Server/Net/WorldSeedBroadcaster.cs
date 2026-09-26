using System;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using Zenject;

namespace _Project.Code.Server.Net
{
    /// <summary>Назначает сид мира при старте сервера и рассылает его клиентам.</summary>
    /// <remarks>
    /// Сид нужен до первого клиента — чтобы поставить игрока на поверхность. Ноль в настройках
    /// означает случайный сид. Параметры рельефа читает только сервер: два ассета в двух
    /// процессах разошлись бы и сломали инвариант 4.
    /// </remarks>
    public sealed class WorldSeedBroadcaster : IInitializable, IDisposable
    {
        private const int RANDOM_SEED_MARKER = 0;

        private readonly NetworkManager _network;
        private readonly WorldSettings _settings;
        private readonly TerrainSettings _terrain;
        private readonly WorldSeed _seed;

        public WorldSeedBroadcaster(NetworkManager network, WorldSettings settings, TerrainSettings terrain, WorldSeed seed)
        {
            _network = network;
            _settings = settings;
            _terrain = terrain;
            _seed = seed;
        }

        public void Initialize()
        {
            _network.ServerManager.OnServerConnectionState += OnServerConnectionState;
            _network.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
        }

        public void Dispose()
        {
            _network.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            _network.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            bool isStarted = args.ConnectionState == LocalConnectionState.Started;

            if (isStarted == false)
                return;

            bool wantsRandomSeed = _settings.Seed == RANDOM_SEED_MARKER;
            int seed = wantsRandomSeed ? RandomSeed() : _settings.Seed;

            _seed.Assign(seed, _terrain.Terrain);
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer == false)
                return;

            WorldSeedMessage message = new(_seed.Value, TerrainShape.GENERATOR_VERSION, _seed.Terrain);
            _network.ServerManager.Broadcast(connection, message);
        }

        /// <remarks>System.Random: выбор сида не входит в симуляцию, а глобальный ГПСЧ движка трогать незачем.</remarks>
        private static int RandomSeed()
        {
            return new Random().Next(int.MinValue, int.MaxValue);
        }
    }
}

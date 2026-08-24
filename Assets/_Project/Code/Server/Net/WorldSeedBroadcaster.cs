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
    /// <summary>
    /// Назначает сид мира на сервере и рассылает его подключившимся клиентам.
    /// </summary>
    /// <remarks>
    /// Сид назначается в момент старта сервера, а не при подключении первого клиента:
    /// серверу он нужен раньше — чтобы поставить игрока на поверхность, надо знать, какая
    /// она. Ноль в настройках означает «взять случайный»: так один и тот же ассет настроек
    /// даёт и воспроизводимый мир для отладки, и разный мир в обычной игре.
    ///
    /// Ассет с параметрами рельефа читает только эта половина. Клиент получает их
    /// сообщением и своего ассета не читает никогда — иначе два ассета в двух процессах
    /// разойдутся и сломают инвариант 4.
    ///
    /// Рассылка повешена на загрузку клиентом стартовых сцен, а не на факт подключения,
    /// по той же причине, что и спавн игрока: до загрузки сцены сообщение приедет клиенту,
    /// которому ещё некуда его положить.
    /// </remarks>
    public sealed class WorldSeedBroadcaster : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly WorldSettings _settings;
        private readonly TerrainSettings _terrain;
        private readonly WorldSeed _seed;

        public WorldSeedBroadcaster(
            NetworkManager network,
            WorldSettings settings,
            TerrainSettings terrain,
            WorldSeed seed)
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

        private static int RandomSeed()
        {
            // System.Random, а не UnityEngine.Random: выбор сида не входит в симуляцию,
            // но глобальным состоянием движка ради него пользоваться незачем.
            return new Random().Next(int.MinValue, int.MaxValue);
        }

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Started)
                return;

            _seed.Assign(_settings.Seed == 0 ? RandomSeed() : _settings.Seed, _terrain.Terrain);
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer == false)
                return;

            WorldSeedMessage message = new WorldSeedMessage(_seed.Value, TerrainShape.GENERATOR_VERSION, _seed.Terrain);

            _network.ServerManager.Broadcast(connection, message);
        }
    }
}

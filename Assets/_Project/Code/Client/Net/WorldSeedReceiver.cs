using System;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Net
{
    /// <remarks>
    /// До этого сообщения клиент не генерирует ни одного чанка: ландшафт по сети не едет,
    /// и мир от чужого сида починить нечем. По той же причине разные версии генератора
    /// рвут соединение сразу — иначе игрок провалится там, где у соседа земля.
    /// </remarks>
    public sealed class WorldSeedReceiver : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly WorldSeed _seed;

        public WorldSeedReceiver(NetworkManager network, WorldSeed seed)
        {
            _network = network;
            _seed = seed;
        }

        public void Initialize()
        {
            _network.ClientManager.RegisterBroadcast<WorldSeedMessage>(OnWorldSeedReceived);
        }

        public void Dispose()
        {
            _network.ClientManager.UnregisterBroadcast<WorldSeedMessage>(OnWorldSeedReceived);
        }

        private void OnWorldSeedReceived(WorldSeedMessage message, Channel channel)
        {
            bool isSameGenerator = message.GeneratorVersion == TerrainShape.GENERATOR_VERSION;

            if (isSameGenerator)
                _seed.Assign(message.Seed, message.Terrain);
            else
                Disconnect(message.GeneratorVersion);
        }

        private void Disconnect(int serverGeneratorVersion)
        {
            int clientGeneratorVersion = TerrainShape.GENERATOR_VERSION;

            Debug.LogError($"Версия генератора мира на сервере — {serverGeneratorVersion}, у клиента — {clientGeneratorVersion}. Миры разойдутся, соединение разорвано.");
            _network.ClientManager.StopConnection();
        }
    }
}

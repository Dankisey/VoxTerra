using System;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.Net
{
    /// <summary>
    /// Принимает сид мира от сервера и отдаёт его конвейеру чанков.
    /// </summary>
    /// <remarks>
    /// До этого сообщения клиент не имеет права сгенерировать ни одного чанка: мир,
    /// построенный от чужого сида, разойдётся с серверным, а по сети ландшафт не едет
    /// и починить расхождение будет нечем.
    ///
    /// Параметры рельефа приезжают этим же сообщением. Своего <c>TerrainSettings</c> клиент
    /// не читает: ассет — источник только для сервера.
    ///
    /// Расхождение версий генератора рвёт соединение немедленно. Тихо продолжать нельзя:
    /// два билда с разными версиями дают из одного сида разный мир, и игрок увидит не
    /// рассинхрон, а «баг физики» — провалится там, где у соседа земля.
    ///
    /// На хосте сообщение приходит самому себе, и это нормальный путь, а не краевой случай:
    /// присвоение сида идемпотентно.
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

        private static string VersionMismatchMessage(int serverVersion)
        {
            int clientVersion = TerrainShape.GENERATOR_VERSION;

            return $"Версия генератора мира на сервере — {serverVersion}, у клиента — {clientVersion}. Миры разойдутся, соединение разорвано.";
        }

        private void OnWorldSeedReceived(WorldSeedMessage message, Channel channel)
        {
            if (message.GeneratorVersion != TerrainShape.GENERATOR_VERSION)
            {
                Debug.LogError(VersionMismatchMessage(message.GeneratorVersion));
                _network.ClientManager.StopConnection();

                return;
            }

            _seed.Assign(message.Seed, message.Terrain);
        }
    }
}

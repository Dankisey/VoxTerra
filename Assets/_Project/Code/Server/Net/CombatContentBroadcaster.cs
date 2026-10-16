using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Net.Messages;
using FishNet.Connection;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Server.Net
{
    /// <summary>Проверяет боевой контент сервера и шлёт его хэш каждому клиенту после загрузки сцены.</summary>
    public sealed class CombatContentBroadcaster : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly CombatCatalog _catalog;

        private ulong _hash;

        public CombatContentBroadcaster(NetworkManager network, CombatCatalog catalog)
        {
            _network = network;
            _catalog = catalog;
        }

        public void Initialize()
        {
            RequireValidCatalog();
            _hash = CombatContentHash.Compute(_catalog.Definitions, _catalog.Aim);
            _network.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
        }

        public void Dispose()
        {
            _network.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
        }

        private void RequireValidCatalog()
        {
            if (_catalog == null)
                throw new InvalidOperationException("CombatCatalog не назначен в GameplayInstaller.");

            List<string> errors = new();

            if (CombatCatalogValidator.TryValidate(_catalog.Definitions, _catalog.Aim, errors) == false)
                throw new InvalidOperationException("CombatCatalog сервера невалиден: " + string.Join("; ", errors));
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer)
                _network.ServerManager.Broadcast(connection, new CombatContentMessage(_hash, _catalog.Aim));
        }
    }
}

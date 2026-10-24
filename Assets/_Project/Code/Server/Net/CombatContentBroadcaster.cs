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
    public sealed class CombatContentBroadcaster : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly CombatCatalog _catalog;

        private readonly CombatCatalogValidator _validator;
        private readonly CombatContentHash _contentHash;
        private ulong _hash;

        public CombatContentBroadcaster(NetworkManager network, CombatCatalog catalog, CombatCatalogValidator validator, CombatContentHash contentHash)
        {
            _network = network;
            _catalog = catalog;
            _validator = validator;
            _contentHash = contentHash;
        }

        public void Initialize()
        {
            RequireValidCatalog();
            _hash = _contentHash.Compute(_catalog.Definitions, _catalog.Aim);
            _network.SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
        }

        public void Dispose()
        {
            _network.SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
        }

        private void RequireValidCatalog()
        {
            if (_catalog == null)
                throw new InvalidOperationException("CombatCatalog is not assigned in GameplayInstaller.");

            List<string> errors = new();

            if (_validator.TryValidate(_catalog.Definitions, _catalog.Aim, errors) == false)
                throw new InvalidOperationException("Server CombatCatalog is invalid: " + string.Join("; ", errors));
        }

        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer)
                _network.ServerManager.Broadcast(connection, new CombatContentMessage(_hash, _catalog.Aim));
        }
    }
}

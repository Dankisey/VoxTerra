using System;
using System.Collections.Generic;
using _Project.Code.Server.Net.Session;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Messages;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Server.Features.Players
{
    public sealed class AppearanceAuthority : IInitializable, IDisposable
    {
        public event Action<NetworkConnection, AppearanceSet> FirstAppearanceChosen;

        private readonly List<string> _errors = new();
        private readonly HashSet<int> _clientsInEditor = new();
        private readonly PickedAppearance _picked = new();
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly CharacterPartCatalog _catalog;
        private readonly IAppearanceStorage _storage;
        private readonly ConnectedPlayers _players;
        private readonly CharacterCatalogValidator _catalogValidator;
        private readonly AppearancePartPicker _partPicker;

        public AppearanceAuthority(
            NetworkManager network,
            Contexts contexts,
            CharacterPartCatalog catalog,
            IAppearanceStorage storage,
            ConnectedPlayers players,
            CharacterCatalogValidator catalogValidator,
            AppearancePartPicker partPicker
        )
        {
            _network = network;
            _game = contexts.game;
            _catalog = catalog;
            _storage = storage;
            _players = players;
            _catalogValidator = catalogValidator;
            _partPicker = partPicker;
        }

        public void Initialize()
        {
            ReportInvalidCatalog();
            _network.ServerManager.RegisterBroadcast<AppearanceRequestMessage>(OnAppearanceRequested);
            _network.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
        }

        public void Dispose()
        {
            _network.ServerManager.UnregisterBroadcast<AppearanceRequestMessage>(OnAppearanceRequested);
            _network.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
        }

        public bool TryLoadSaved(NetworkConnection connection, out AppearanceSet appearance)
        {
            appearance = default;
            bool hasProfile = _players.TryGet(connection.ClientId, out ConnectedPlayer player);

            return hasProfile
                && _storage.TryLoad(player.ProfileId, out appearance)
                && IsValid(appearance);
        }

        public void AskForFirstAppearance(NetworkConnection connection)
        {
            _clientsInEditor.Add(connection.ClientId);
            _network.ServerManager.Broadcast(connection, new AppearanceNeededMessage());
        }

        private void ReportInvalidCatalog()
        {
            _errors.Clear();

            if (_catalogValidator.TryValidateRaces(_catalog, _errors) == false)
                Debug.LogError($"Character catalog is invalid: {string.Join("; ", _errors)}");
        }

        private bool IsValid(AppearanceSet appearance)
        {
            return _partPicker.TryPick(appearance, _catalog, _picked);
        }

        private void OnAppearanceRequested(NetworkConnection connection, AppearanceRequestMessage message, Channel channel)
        {
            AppearanceSet appearance = message.Appearance;
            bool isAccepted = IsValid(appearance) && TryApply(connection, appearance);

            if (isAccepted == false)
                Debug.LogWarning($"Appearance request from connection {connection.ClientId} rejected: race {appearance.RaceId} is outside the catalog or the change is not allowed now.");

            _network.ServerManager.Broadcast(connection, new AppearanceAnswerMessage(isAccepted));
        }

        private bool TryApply(NetworkConnection connection, AppearanceSet appearance)
        {
            int clientId = connection.ClientId;

            if (_players.TryGet(clientId, out ConnectedPlayer player) == false)
                return false;

            if (_clientsInEditor.Remove(clientId))
            {
                _storage.Save(player.ProfileId, appearance);
                FirstAppearanceChosen?.Invoke(connection, appearance);

                return true;
            }

            return TryChangeLive(clientId, player.ProfileId, appearance);
        }

        private bool TryChangeLive(int clientId, string profileId, AppearanceSet appearance)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            GameEntity entity = _game.GetEntityWithOwnerConnectionId(clientId);

            if (entity == null)
                return false;

            entity.ReplaceAppearance(appearance);
            _storage.Save(profileId, appearance);

            return true;
#else
            return false;
#endif
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Stopped)
                _clientsInEditor.Remove(connection.ClientId);
        }
    }
}

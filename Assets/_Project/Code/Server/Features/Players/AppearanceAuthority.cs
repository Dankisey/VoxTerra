using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Messages;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>Выдаёт игроку внешность при спавне и меняет её по запросу.</summary>
    /// <remarks>
    /// Оба входа в одном классе, чтобы проверка по каталогу была одна. Запрос клиента проверяется
    /// недоверчиво и при ошибке выбрасывается без разрыва: расхождение каталогов выглядит
    /// так же, как обман.
    /// </remarks>
    public sealed class AppearanceAuthority : IInitializable, IDisposable
    {
        private readonly List<string> _errors = new();
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CharacterPartCatalog _catalog;
        private readonly IAppearanceStorage _storage;

        public AppearanceAuthority(
            NetworkManager network,
            Contexts contexts,
            NetworkObjectRegistry objects,
            CharacterPartCatalog catalog,
            IAppearanceStorage storage
        )
        {
            _network = network;
            _game = contexts.game;
            _objects = objects;
            _catalog = catalog;
            _storage = storage;
        }

        public void Initialize()
        {
            _network.ServerManager.RegisterBroadcast<AppearanceRequestMessage>(OnAppearanceRequested);
        }

        public void Dispose()
        {
            _network.ServerManager.UnregisterBroadcast<AppearanceRequestMessage>(OnAppearanceRequested);
        }

        /// <remarks>
        /// Сохранённая внешность тоже проверяется: сейв мог пережить удалённую часть.
        /// Не прошла — берётся набор по умолчанию, а не пустой: персонажа без головы не бывает.
        /// </remarks>
        public AppearanceSet AppearanceOf(int clientId)
        {
            bool hasValidSave = _storage.TryLoad(clientId, out AppearanceSet saved) && IsValid(saved);

            return hasValidSave ? saved : AppearanceSet.FromPreset(_catalog.DefaultPreset);
        }

        private bool IsValid(AppearanceSet appearance)
        {
            _errors.Clear();

            return CharacterCatalogValidator.TryValidateAppearance(appearance, _catalog.Parts, _errors);
        }

        private void OnAppearanceRequested(NetworkConnection connection, AppearanceRequestMessage message, Channel channel)
        {
            int clientId = connection.ClientId;
            AppearanceSet appearance = message.Appearance;

            if (IsValid(appearance) == false)
            {
                string errors = string.Join("; ", _errors);
                Debug.LogWarning($"Запрос смены внешности от соединения {clientId} отвергнут: {errors}");

                return;
            }

            GameEntity entity = _game.GetEntityWithOwnerConnectionId(clientId);

            if (entity == null || _objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge) == false)
                return;

            entity.ReplaceAppearance(appearance);
            bridge.WriteAppearance(appearance);
            _storage.Save(clientId, appearance);
        }
    }
}

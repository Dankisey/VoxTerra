using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Net;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Transporting;
using UnityEngine;
using Zenject;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Решает, какая у игрока внешность: выдаёт её при спавне и меняет по запросу.
    /// </summary>
    /// <remarks>
    /// Оба входа держит один сервис намеренно: и там, и там ответ на один и тот же вопрос —
    /// «какой набор частей сервер считает законным». Разложи это по двум классам, и проверка
    /// по каталогу окажется в двух местах, а разойдутся они на первой же новой части.
    ///
    /// Клиент присылает <b>намерение</b> (инвариант 10), поэтому запрос проверяется целиком
    /// и недоверчиво: номер части в пакете — это байт, и байт может быть любым. Не прошло
    /// проверку — запрос молча выбрасывается, внешность остаётся прежней. Ронять соединение
    /// из-за него не за что: расхождение каталогов у клиента и сервера выглядит точно так же,
    /// как попытка обмана.
    ///
    /// Ошибки складываются в переиспользуемый список: запрос приходит редко, но выделять
    /// на каждый по списку строк незачем.
    /// </remarks>
    public sealed class AppearanceAuthority : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly NetworkObjectRegistry _objects;
        private readonly CharacterPartCatalog _catalog;
        private readonly IAppearanceStorage _storage;
        private readonly List<string> _errors = new List<string>();

        public AppearanceAuthority(
            NetworkManager network,
            Contexts contexts,
            NetworkObjectRegistry objects,
            CharacterPartCatalog catalog,
            IAppearanceStorage storage)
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

        /// <summary>
        /// Внешность, с которой игрок появляется в мире. Зовётся фабрикой игрока.
        /// </summary>
        /// <remarks>
        /// Сохранённая внешность проверяется по каталогу так же, как присланная клиентом:
        /// сейв мог быть сделан на каталоге, в котором часть ещё существовала. Не прошла —
        /// берётся набор по умолчанию, а не пустой: персонаж без головы не бывает.
        /// </remarks>
        public AppearanceSet AppearanceOf(int clientId)
        {
            if (_storage.TryLoad(clientId, out AppearanceSet saved) && IsValid(saved))
                return saved;

            return AppearanceSet.FromPreset(_catalog.DefaultPreset);
        }

        private bool IsValid(AppearanceSet appearance)
        {
            _errors.Clear();

            return CharacterCatalogValidation.TryValidateAppearance(appearance, _catalog.Parts, _errors);
        }

        private void OnAppearanceRequested(NetworkConnection connection, AppearanceRequestMessage message, Channel channel)
        {
            if (IsValid(message.Appearance) == false)
            {
                Debug.LogWarning($"Запрос смены внешности от соединения {connection.ClientId} отвергнут: {string.Join("; ", _errors)}");

                return;
            }

            GameEntity entity = _game.GetEntityWithOwnerConnectionId(connection.ClientId);

            if (entity == null)
                return;

            if (_objects.TryGetBridge(entity.networkId.Value, out PlayerNetworkBridge bridge) == false)
                return;

            entity.ReplaceAppearance(message.Appearance);
            bridge.WriteAppearance(message.Appearance);
            _storage.Save(connection.ClientId, message.Appearance);
        }
    }
}

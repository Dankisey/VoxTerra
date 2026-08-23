using System;
using System.Threading;
using _Project.Code.Client.Infrastructure;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using Cysharp.Threading.Tasks;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation
{
    /// <summary>
    /// Создаёт сущность игрока и её отображение.
    /// </summary>
    /// <remarks>
    /// Фабрика — одно из двух мест, где вообще позволено создавать сущности (второе —
    /// системы). Она же отвечает за то, чтобы состав компонентов совпадал с тем, чего ждут
    /// группы систем: сущность без Velocity просто не попадёт в движение, и никакой ошибки
    /// при этом не будет.
    ///
    /// В вехе M2 создание сущности переедет на сервер, а клиенту останется только
    /// отображение. Именно поэтому состав сущности и загрузка префаба разнесены по разным
    /// методам: первый станет серверным, второй останется клиентским.
    /// </remarks>
    public sealed class PlayerFactory
    {
        private const string PLAYER_ASSET_ADDRESS = "Player";
        private const float PLAYER_SPEED = 6f;
        private const float PLAYER_JUMP_SPEED = 9f;

        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly IAssetProvider _assets;
        private readonly EntityViewRegistry _views;

        public PlayerFactory(
            Contexts contexts,
            NetworkIdAllocator networkIds,
            IAssetProvider assets,
            EntityViewRegistry views)
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _assets = assets;
            _views = views;
        }

        public async UniTask<EntityView> CreateLocalPlayerAsync(float3 spawnPosition, CancellationToken cancellationToken)
        {
            GameObject prefab = await _assets.LoadAsync<GameObject>(PLAYER_ASSET_ADDRESS, cancellationToken);

            uint networkId = _networkIds.Allocate();
            CreateEntity(networkId, spawnPosition);

            return CreateView(prefab, networkId, spawnPosition);
        }

        private void CreateEntity(uint networkId, float3 spawnPosition)
        {
            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.isPlayer = true;
            entity.isLocalPlayer = true;

            entity.AddPosition(spawnPosition);
            entity.AddRotation(quaternion.identity);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddSpeed(PLAYER_SPEED);
            entity.AddJumpSpeed(PLAYER_JUMP_SPEED);
            entity.AddInput(default(InputCommand));

            // Персонаж появляется стоящим на земле: иначе первый тик уходит на падение,
            // и прыжок, нажатый сразу после спавна, не срабатывает.
            entity.isGrounded = true;
        }

        private EntityView CreateView(GameObject prefab, uint networkId, float3 spawnPosition)
        {
            Vector3 position = spawnPosition;
            GameObject instance = UnityEngine.Object.Instantiate(prefab, position, Quaternion.identity);

            if (instance.TryGetComponent(out EntityView view) == false)
                throw new InvalidOperationException($"Префаб по адресу {PLAYER_ASSET_ADDRESS} не содержит компонент {nameof(EntityView)}.");

            view.Snap(spawnPosition, quaternion.identity);
            _views.Register(networkId, view);

            return view;
        }
    }
}

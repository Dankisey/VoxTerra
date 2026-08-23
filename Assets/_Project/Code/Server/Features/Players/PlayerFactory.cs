using System;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Object;
using FishNet.Object;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>
    /// Создаёт и уничтожает игроков на сервере: сущность симуляции и её сетевой объект.
    /// </summary>
    /// <remarks>
    /// Фабрика отвечает за то, чтобы состав компонентов совпадал с тем, чего ждут группы
    /// систем: сущность без нужного компонента просто не попадёт в группу, и никакой ошибки
    /// при этом не будет.
    ///
    /// Сетевой объект создаётся здесь же и обязательно спавнится с указанием соединения —
    /// без владельца клиент не сможет прислать за него ввод.
    ///
    /// Префаб берётся из коллекции сетевых префабов FishNet, а не через Addressables.
    /// Это не вкусовщина: в билде обе ссылки дают <b>разные копии</b> одного ассета, и объект,
    /// созданный из копии Addressables, для FishNet чужой — у него нет ни идентификатора
    /// префаба, ни инициализации, и спавн ломается. В редакторе обе ссылки ведут на один
    /// и тот же ассет, поэтому ошибка проявляется только в собранной игре.
    /// </remarks>
    public sealed class PlayerFactory
    {
        private const float PLAYER_SPEED = 6f;
        private const float PLAYER_JUMP_SPEED = 9f;

        /// <summary>
        /// Габариты персонажа. Радиус даёт и капсулу для столкновений между персонажами,
        /// и половину ширины коробки для столкновений с воксельной сеткой.
        /// </summary>
        /// <remarks>
        /// Ширина 0.8 меньше блока сознательно: коробка ровно в блок влезает в проём
        /// шириной в блок с нулевым зазором, и дальше поведение определяет знак округления.
        /// С запасом в 0.2 м этой проблемы нет.
        /// </remarks>
        private const float PLAYER_CAPSULE_RADIUS = 0.4f;
        private const float PLAYER_CAPSULE_HEIGHT = 2f;

        /// <summary>Расстояние между точками появления соседних игроков, чтобы они не возникали друг в друге.</summary>
        private const float SPAWN_SPACING = 2f;

        /// <summary>
        /// Высота появления. Выше любого рельефа: персонаж падает и приземляется сам.
        /// Появление прямо на поверхности считает план 04 — там сервер узнаёт высоту
        /// из генератора, не генерируя ради этого чанк.
        /// </summary>
        private const float SPAWN_HEIGHT = 130f;

        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;

        private NetworkObject _prefab;

        public PlayerFactory(
            Contexts contexts,
            NetworkIdAllocator networkIds,
            NetworkManager network,
            NetworkObjectRegistry objects)
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _network = network;
            _objects = objects;
        }

        public void Create(NetworkConnection connection)
        {
            uint networkId = _networkIds.Allocate();
            float3 spawnPosition = SpawnPositionOf(connection.ClientId);
            GameEntity entity = CreateEntity(networkId, connection.ClientId, spawnPosition);

            NetworkObject instance = UnityEngine.Object.Instantiate(PlayerPrefab(), spawnPosition, Quaternion.identity);

            instance.GetComponent<PlayerNetworkBridge>().LinkEntity(entity);
            _objects.Register(networkId, instance.transform);
            _network.ServerManager.Spawn(instance, connection);
        }

        public void Destroy(int clientId)
        {
            GameEntity entity = _game.GetEntityWithOwnerConnectionId(clientId);

            if (entity == null)
                return;

            uint networkId = entity.networkId.Value;

            if (_objects.TryGet(networkId, out Transform objectTransform))
                _network.ServerManager.Despawn(objectTransform.gameObject);

            _objects.Unregister(networkId);
            entity.Destroy();
        }

        private NetworkObject PlayerPrefab()
        {
            if (_prefab != null)
                return _prefab;

            PrefabObjects prefabs = _network.SpawnablePrefabs;

            for (int i = 0; i < prefabs.GetObjectCount(); i++)
            {
                NetworkObject candidate = prefabs.GetObject(true, i);

                if (candidate == null || candidate.GetComponent<PlayerNetworkBridge>() == null)
                    continue;

                _prefab = candidate;

                return _prefab;
            }

            throw new InvalidOperationException(
                $"В коллекции сетевых префабов FishNet нет префаба с компонентом {nameof(PlayerNetworkBridge)}.");
        }

        private static float3 SpawnPositionOf(int clientId)
        {
            return new float3(clientId * SPAWN_SPACING, SPAWN_HEIGHT, 0f);
        }

        private GameEntity CreateEntity(uint networkId, int clientId, float3 spawnPosition)
        {
            GameEntity entity = _game.CreateEntity();

            entity.AddNetworkId(networkId);
            entity.AddOwnerConnectionId(clientId);
            entity.isPlayer = true;

            entity.AddPosition(spawnPosition);
            entity.AddRotation(quaternion.identity);
            entity.AddVelocity(float3.zero);
            entity.AddDirection(float3.zero);
            entity.AddSpeed(PLAYER_SPEED);
            entity.AddJumpSpeed(PLAYER_JUMP_SPEED);
            entity.AddCapsuleShape(PLAYER_CAPSULE_RADIUS, PLAYER_CAPSULE_HEIGHT);
            entity.AddInput(default(InputCommand));

            // Персонаж появляется в воздухе над рельефом и падает на землю сам:
            // высота поверхности под точкой появления станет известна в плане 04.
            entity.isGrounded = false;

            return entity;
        }
    }
}

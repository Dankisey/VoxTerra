using System;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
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

        /// <summary>Сколько точек по спирали пробуется, прежде чем сдаться и появиться на воде.</summary>
        private const int SPAWN_SEARCH_STEPS = 64;

        /// <summary>Шаг спирали поиска суши в метрах. Крупный: соседние колонны почти всегда одной высоты.</summary>
        private const float SPAWN_SEARCH_STEP = 16f;

        private readonly GameContext _game;
        private readonly NetworkIdAllocator _networkIds;
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;
        private readonly WorldSeed _seed;

        private NetworkObject _prefab;

        public PlayerFactory(
            Contexts contexts,
            NetworkIdAllocator networkIds,
            NetworkManager network,
            NetworkObjectRegistry objects,
            WorldSeed seed)
        {
            _game = contexts.game;
            _networkIds = networkIds;
            _network = network;
            _objects = objects;
            _seed = seed;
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

        /// <summary>
        /// Точка появления: ступни ровно на поверхности рельефа, а не в воздухе над ним.
        /// </summary>
        /// <remarks>
        /// Чанк ради этого не генерируется: высота поверхности — чистая функция от координаты
        /// и сида, считается за микросекунды и не требует ни хранилища, ни задания. Ровно
        /// ради этого она и сделана публичной статической.
        ///
        /// Если под точкой вода, точка сдвигается по спирали, пока не найдётся суша. Не нашлась
        /// за отведённое число проб — появляемся на уровне моря: игрок выйдет на берег сам,
        /// и это лучше, чем зависший старт.
        /// </remarks>
        private float3 SpawnPositionOf(int clientId)
        {
            float2 origin = new float2(clientId * SPAWN_SPACING, 0f);

            for (int step = 0; step < SPAWN_SEARCH_STEPS; step++)
            {
                float2 column = origin + SpiralOffsetOf(step) * SPAWN_SEARCH_STEP;
                int surfaceHeight = TerrainShape.SurfaceHeight(column, _seed.Value);

                if (surfaceHeight > WorldConstants.SEA_LEVEL)
                    return new float3(column.x, surfaceHeight + 1, column.y);
            }

            return new float3(origin.x, WorldConstants.SEA_LEVEL + 1, origin.y);
        }

        /// <summary>Смещение шага квадратной спирали: шаг 0 — центр, дальше кольцами наружу.</summary>
        private static float2 SpiralOffsetOf(int step)
        {
            int x = 0;
            int z = 0;
            int stepX = 0;
            int stepZ = -1;

            for (int i = 0; i < step; i++)
            {
                bool isCorner = x == z || (x < 0 && x == -z) || (x > 0 && x == 1 - z);

                if (isCorner)
                {
                    int turned = stepX;
                    stepX = -stepZ;
                    stepZ = turned;
                }

                x += stepX;
                z += stepZ;
            }

            return new float2(x, z);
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

            // Флаг земли выставит система проверки опоры на первом же тике: она смотрит
            // на воксели под ногами, а фабрика в эту проверку лезть не должна.
            entity.isGrounded = false;

            return entity;
        }
    }
}

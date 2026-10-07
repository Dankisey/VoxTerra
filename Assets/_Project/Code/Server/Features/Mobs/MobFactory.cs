using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Server.Features.Mobs
{
    /// <summary>Создаёт и убирает существо на сервере: сущность симуляции и её сетевой объект.</summary>
    /// <remarks>
    /// Тот же путь, что у игрока: номер выдаёт <c>NetworkIdAllocator</c>, и репликатор берёт его
    /// <b>до</b> спавна вместе со всеми помеченными компонентами — вид, тело, здоровье, сторона
    /// уезжают сами. Клиент своих номеров не выводит ни из чего.
    /// Владельца у объекта нет: существом правит сервер. Сервер с испорченными видами не поднимается,
    /// как и с невалидным боевым каталогом.
    /// </remarks>
    public sealed class MobFactory : IMobSpawnFactory
    {
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;
        private readonly MobEntityFactory _entities;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;

        private NetworkObject _prefab;

        public MobFactory(
            NetworkManager network,
            NetworkObjectRegistry objects,
            MobEntityFactory entities,
            IWorld world,
            MovementSettings movement,
            MobSettings settings,
            CombatCatalog catalog
        )
        {
            _network = network;
            _objects = objects;
            _entities = entities;
            _world = world;
            _movement = movement;

            RequireValid(settings, catalog);
        }

        private NetworkObject Prefab => _prefab ??= SpawnablePrefabFinder.Find<MobNetworkBridge>(_network);

        public GameEntity Create(MobSpeciesDefinition species, MobSpawn spawn)
        {
            GameEntity entity = _entities.Create(species, spawn);

            if (species.IsFlying)
                PlaceFlyingMob(entity, spawn.Feet);

            uint networkId = entity.networkId.Value;

            Vector3 position = entity.position.Value;
            Quaternion rotation = entity.rotation.Value;
            NetworkObject instance = Object.Instantiate(Prefab, position, rotation);
            MobNetworkBridge bridge = instance.GetComponent<MobNetworkBridge>();

            instance.GetComponent<EntityReplicator>().TrackServerEntity(entity);
            _objects.Register(networkId, instance.transform, bridge);
            _network.ServerManager.Spawn(instance);

            return entity;
        }

        public void Destroy(GameEntity entity)
        {
            uint networkId = entity.networkId.Value;

            if (_objects.TryGet(networkId, out Transform objectTransform))
                _network.ServerManager.Despawn(objectTransform.gameObject);

            _objects.Unregister(networkId);
            entity.Destroy();
        }

        /// <remarks>Проверяется весь подъём: свободная точка над крышей не разрешает пройти сквозь неё.</remarks>
        private void PlaceFlyingMob(GameEntity entity, float3 surfaceFeet)
        {
            MovementBody body = new MovementBody
            {
                Radius = entity.capsuleShape.Radius,
                Height = entity.capsuleShape.Height
            };
            float3 spawnFeet = FlyingSpawnPlacement.FindAtHeight(surfaceFeet, entity.flight.TargetHeight, body, _world, _movement);

            entity.ReplacePosition(spawnFeet);
        }

        private static void RequireValid(MobSettings settings, CombatCatalog catalog)
        {
            List<string> errors = new List<string>();

            if (MobSettingsValidator.TryValidate(settings, catalog.Definitions, errors))
                return;

            string reasons = string.Join("\n", errors);

            throw new InvalidOperationException("Настройки мобов не прошли проверку:\n" + reasons);
        }
    }
}

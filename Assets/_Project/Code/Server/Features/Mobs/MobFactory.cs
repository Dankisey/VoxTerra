using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using FishNet.Object;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Server.Features.Mobs
{
    /// <summary>Создаёт и убирает существо на сервере: сущность симуляции и её сетевой объект.</summary>
    /// <remarks>
    /// Тот же путь, что у игрока: номер выдаёт <c>NetworkIdAllocator</c> и мост получает его
    /// <b>до</b> спавна, вместе с видом и телом, — клиент своих номеров не выводит ни из чего.
    /// Владельца у объекта нет: существом правит сервер. Сервер с испорченными видами не поднимается,
    /// как и с невалидным боевым каталогом.
    /// </remarks>
    public sealed class MobFactory
    {
        private readonly NetworkManager _network;
        private readonly NetworkObjectRegistry _objects;
        private readonly MobEntityFactory _entities;

        private NetworkObject _prefab;

        public MobFactory(
            NetworkManager network,
            NetworkObjectRegistry objects,
            MobEntityFactory entities,
            MobSettings settings,
            CombatCatalog catalog
        )
        {
            _network = network;
            _objects = objects;
            _entities = entities;

            RequireValid(settings, catalog);
        }

        private NetworkObject Prefab => _prefab ??= SpawnablePrefabFinder.Find<MobNetworkBridge>(_network);

        public GameEntity Create(MobSpeciesDefinition species, float3 feet, float yaw, uint packId)
        {
            GameEntity entity = _entities.Create(species, feet, yaw, packId);
            uint networkId = entity.networkId.Value;

            Vector3 position = feet;
            Quaternion rotation = entity.rotation.Value;
            NetworkObject instance = Object.Instantiate(Prefab, position, rotation);
            MobNetworkBridge bridge = instance.GetComponent<MobNetworkBridge>();

            bridge.LinkEntity(entity);
            bridge.WriteNetworkId(networkId);
            bridge.WriteIdentity(species.Id, BodyOf(species), entity.teamId.Value);
            bridge.WriteHealth(entity.health.Current, entity.health.Max, entity.isDead, entity.lastDamagedTick.Value);
            bridge.WriteAction(entity.combatActionState.Value);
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

        private static MovementBody BodyOf(MobSpeciesDefinition species)
        {
            return new MovementBody
            {
                Radius = species.Radius,
                Height = species.Height,
                Speed = species.MoveSpeed
            };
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

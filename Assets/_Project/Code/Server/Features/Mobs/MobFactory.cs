using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Unity.Mathematics;

namespace _Project.Code.Server.Features.Mobs
{
    public sealed class MobFactory : IMobSpawnFactory
    {
        private readonly NetworkManager _network;
        private readonly NetworkObjectSpawner _spawner;
        private readonly MobEntityFactory _entities;
        private readonly IWorld _world;
        private readonly MovementSettings _movement;

        private NetworkObject _prefab;
        private readonly FlyingSpawnPlacement _flyingSpawnPlacement;
        private readonly SpawnablePrefabFinder _spawnablePrefabFinder;
        private readonly MobSpeciesPicker _mobSpeciesPicker;
        private readonly MobSettingsValidator _settingsValidator;

        public MobFactory(
            NetworkManager network,
            NetworkObjectSpawner spawner,
            MobEntityFactory entities,
            IWorld world,
            MovementSettings movement,
            MobSettings settings,
            CombatCatalog catalog,
            FlyingSpawnPlacement flyingSpawnPlacementDependency,
            SpawnablePrefabFinder spawnablePrefabFinderDependency,
            MobSpeciesPicker mobSpeciesPickerDependency,
            MobSettingsValidator settingsValidator
        )
        {
            _settingsValidator = settingsValidator;
            _mobSpeciesPicker = mobSpeciesPickerDependency;
            _flyingSpawnPlacement = flyingSpawnPlacementDependency;
            _spawnablePrefabFinder = spawnablePrefabFinderDependency;
            _network = network;
            _spawner = spawner;
            _entities = entities;
            _world = world;
            _movement = movement;

            RequireValid(settings, catalog);
        }

        private NetworkObject Prefab => _prefab ??= _spawnablePrefabFinder.Find<MobNetworkBridge>(_network);

        public GameEntity Create(MobSpeciesDefinition species, MobSpawn spawn)
        {
            GameEntity entity = _entities.Create(species, spawn);

            if (species.IsFlying)
                PlaceFlyingMob(entity, spawn.Feet);

            _spawner.Spawn<MobNetworkBridge>(entity, Prefab, owner: null, prepareBridge: NothingToPrepare);

            return entity;
        }

        public void Destroy(GameEntity entity)
        {
            _spawner.Despawn(entity);
        }

        private void NothingToPrepare(MobNetworkBridge bridge)
        {
        }

        private void PlaceFlyingMob(GameEntity entity, float3 surfaceFeet)
        {
            MovementBody body = new MovementBody
            {
                Radius = entity.capsuleShape.Radius,
                Height = entity.capsuleShape.Height
            };
            float3 spawnFeet = _flyingSpawnPlacement.FindAtHeight(surfaceFeet, entity.flight.TargetHeight, body, _world, _movement);

            entity.ReplacePosition(spawnFeet);
        }

        private void RequireValid(MobSettings settings, CombatCatalog catalog)
        {
            List<string> errors = new List<string>();

            if (_settingsValidator.TryValidate(settings, catalog.Definitions, errors))
                return;

            string reasons = string.Join("\n", errors);

            throw new InvalidOperationException("Mob settings validation failed:\n" + reasons);
        }
    }
}

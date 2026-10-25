using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Gameplay.Features.Spawn.Systems;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    public sealed class MobSpawnTestScene : IDisposable, IMobSpawnFactory
    {
        private readonly CombatCatalog _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
        private const int DEFAULT_CAMP_SIZE = 2;

        private readonly MobSpeciesDefinition _species;
        private readonly List<Object> _camps = new List<Object>();
        private readonly MobEntityFactory _entities;
        private readonly NetworkIdAllocator _ids;
        private readonly UpdateMobSpawnMemorySystem _memory;
        private readonly DespawnMobsSystem _despawn;
        private readonly SpawnWorldMobsSystem _spawn;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly MobCampDefinition.MobCampDefinitionCreator _mobCampDefinitionCreator;
        private readonly MobSpeciesDefinition.MobSpeciesDefinitionCreator _mobSpeciesDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public MobSpawnTestScene(int seed = 12345)
        {
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _mobCampDefinitionCreator = _testComposition.Get<MobCampDefinition.MobCampDefinitionCreator>();
            _mobSpeciesDefinitionCreator = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>();
            _species = _testComposition.Get<MobSpeciesDefinition.MobSpeciesDefinitionCreator>().Create(1, null);
            Contexts = new Contexts();
            World = new MobSpawnTestWorld();
            Seed = World.CreateSeed(seed);
            Settings = ScriptableObject.CreateInstance<MobSettings>();
            WorldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            SerializedObject settingsObject = new SerializedObject(WorldSettings);
            settingsObject.FindProperty(WorldSettings.SIMULATION_RADIUS_CHUNKS_FIELD).intValue = 1;
            settingsObject.FindProperty(WorldSettings.UNLOAD_HYSTERESIS_CHUNKS_FIELD).intValue = 1;
            settingsObject.ApplyModifiedPropertiesWithoutUndo();
            Settings.SetSpawningForAuthoring(new MobSpawnSettings()
                .WithCampChance(1f)
                .WithWandererChance(0f)
                .WithCheckIntervalTicks(1)
                .WithMaxSpawnsPerCheck(1000)
                .WithRespawnTicks(100)
            );
            Settings.SetCorpseTicksForAuthoring(2);
            Settings.AddSpeciesForAuthoring(_species);
            Settings.Spawning.WithWanderers(new MobSpeciesChance(_species));
            UseCampSize(DEFAULT_CAMP_SIZE);
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _ids = new NetworkIdAllocator(Contexts);
            _entities = new MobEntityFactory(Contexts, _ids, _catalog, Settings);
            _memory = new UpdateMobSpawnMemorySystem(Contexts, Settings);
            _despawn = new DespawnMobsSystem(Contexts, this, Settings, WorldSettings, World, mobSpawnAreaDependency: _testComposition.Get<MobSpawnArea>());
            _spawn = new SpawnWorldMobsSystem(Contexts, this, new PackEntityFactory(Contexts, _ids), Settings, WorldSettings, Seed, World, _catalog,
                mobSpawnAreaDependency: _testComposition.Get<MobSpawnArea>(),
                mobSpawnLayoutDependency: _testComposition.Get<MobSpawnLayout>(),
                mobSpawnPlacementDependency: _testComposition.Get<MobSpawnPlacement>(),
                mobSpawnVisibilityDependency: _testComposition.Get<MobSpawnVisibility>()
            );
        }

        public Contexts Contexts { get; }
        public MobSpawnTestWorld World { get; }
        public WorldSeed Seed { get; }
        public MobSettings Settings { get; }
        public WorldSettings WorldSettings { get; }
        public MobSpeciesDefinition Species => _species;
        public GameContext Game => Contexts.game;

        public GameEntity Create(MobSpeciesDefinition species, MobSpawn spawn)
        {
            return _entities.Create(species, spawn);
        }

        public void Destroy(GameEntity entity)
        {
            entity.Destroy();
        }

        public GameEntity AddPlayer(float3 feet)
        {
            GameEntity player = Game.CreateEntity();
            player.AddNetworkId(_ids.Allocate());
            player.isPlayer = true;
            player.AddPosition(feet);
            player.AddCapsuleShape(0.4f, 2f);
            player.AddInput(new InputCommand(1u, float2.zero, 0f, 0f, false));

            return player;
        }

        public void UseCampSize(int count)
        {
            UseCamp(_mobCampDefinitionCreator.Create(new MobCampGroup(count, count, new MobSpeciesChance(_species))));
        }

        public void UseCamp(MobCampDefinition camp)
        {
            _camps.Add(camp);
            Settings.Spawning.WithCamps(camp);
        }

        public void Step(uint tick)
        {
            Game.ReplaceSimulationTick((int)tick);
            _memory.Execute();
            _despawn.Execute();
            _spawn.Execute();
        }

        public List<GameEntity> Mobs()
        {
            List<GameEntity> mobs = new List<GameEntity>();
            Game.GetGroup(GameMatcher.AllOf(GameMatcher.Mob, GameMatcher.MobSpawnKey)).GetEntities(mobs);
            mobs.Sort((first, second) => first.mobSpawnKey.Value.CompareTo(second.mobSpawnKey.Value));

            return mobs;
        }

        public void Dispose()
        {
            foreach (Object camp in _camps)
                Object.DestroyImmediate(camp);

            Object.DestroyImmediate(_species);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(Settings);
            Object.DestroyImmediate(WorldSettings);
            Game.DestroyAllEntities();
        }
    }
}

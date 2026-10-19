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

namespace _Project.Code.Tests.AI
{
    /// <summary>Настоящие фабрика сущностей и жизненный цикл без сетевой инфраструктуры.</summary>
    public sealed class MobSpawnTestScene : IDisposable, IMobSpawnFactory
    {
        private readonly CombatCatalog _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
        private const int DEFAULT_CAMP_SIZE = 2;

        private readonly MobSpeciesDefinition _species = MobSpeciesDefinition.Create(1, null);
        private readonly List<Object> _camps = new List<Object>();
        private readonly MobEntityFactory _entities;
        private readonly NetworkIdAllocator _ids;
        private readonly UpdateMobSpawnMemorySystem _memory;
        private readonly DespawnMobsSystem _despawn;
        private readonly SpawnWorldMobsSystem _spawn;

        public MobSpawnTestScene(int seed = 12345)
        {
            Contexts = new Contexts();
            World = new MobSpawnTestWorld();
            Seed = World.CreateSeed(seed);
            Settings = ScriptableObject.CreateInstance<MobSettings>();
            WorldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            SerializedObject settingsObject = new SerializedObject(WorldSettings);
            settingsObject.FindProperty("_simulationRadiusChunks").intValue = 1;
            settingsObject.FindProperty("_unloadHysteresisChunks").intValue = 1;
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
            Settings.Spawning.WithWanderers(MobSpeciesChance.Create(_species));
            UseCampSize(DEFAULT_CAMP_SIZE);
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _ids = new NetworkIdAllocator(Contexts);
            _entities = new MobEntityFactory(Contexts, _ids, _catalog, Settings);
            _memory = new UpdateMobSpawnMemorySystem(Contexts, Settings);
            _despawn = new DespawnMobsSystem(Contexts, this, Settings, WorldSettings, World);
            _spawn = new SpawnWorldMobsSystem(Contexts, this, new PackEntityFactory(Contexts, _ids), Settings, WorldSettings, Seed, World, _catalog);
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

        /// <summary>Единственный лагерь мира — строка из ровно этого числа мобов вида сцены.</summary>
        public void UseCampSize(int count)
        {
            UseCamp(MobCampDefinition.Create(MobCampGroup.Create(count, count, MobSpeciesChance.Create(_species))));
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

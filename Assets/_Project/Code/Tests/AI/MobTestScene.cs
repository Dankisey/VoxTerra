using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Spawn;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.AI
{
    /// <summary>Мир с полом, настоящий волколак и весь серверный тик в игровом порядке.</summary>
    /// <remarks>
    /// Фичи и порядок — серверные, кроме появления мобов по лагерям. Тестовые копии видов принадлежат Creatures,
    /// чтобы проверка погони не зависела от авторинга фракций. Игрока двигает тест.
    /// </remarks>
    public sealed class MobTestScene : IDisposable
    {
        public const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;

        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string TROLL_PATH = "Assets/_Project/Settings/Mobs/Species/Troll.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string SPEARMAN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinSpearman.asset";
        private const string CATALOG_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const uint FIRST_TICK = 1000u;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float PLAYER_HEALTH = 100f;
        private const float DURABLE_PLAYER_HEALTH = 100000f;
        private const byte PLAYER_TEAM = 0;
        private const int MAX_VISITED_NODES = 1000;
        private const int SEARCHES_PER_TICK = 8;

        private readonly MovementTestWorld _world = new MovementTestWorld();
        private readonly CombatCatalog _catalog;
        private readonly MobSettings _settings = ScriptableObject.CreateInstance<MobSettings>();
        private readonly PathSearchSettings _pathSearch = ScriptableObject.CreateInstance<PathSearchSettings>();
        private readonly MobSpeciesDefinition _wolf;
        private readonly MobSpeciesDefinition _bat;
        private readonly List<MobSpeciesDefinition> _projectSpecies = new List<MobSpeciesDefinition>();
        private readonly NetworkIdAllocator _networkIds;
        private readonly MobEntityFactory _mobs;
        private readonly ParallelPathfinder _pathfinder;
        private readonly SimulationTestHost _simulation;

        public MobTestScene(int seed)
            : this(seed, false)
        {
        }

        /// <remarks>Копия настоящего каталога: виды проекта (тролль, гоблин) ссылаются на его действия.</remarks>
        private MobTestScene(int seed, bool usesProjectCombat)
        {
            _catalog = usesProjectCombat
                ? Object.Instantiate(AssetDatabase.LoadAssetAtPath<CombatCatalog>(CATALOG_PATH))
                : ScriptableObject.CreateInstance<CombatCatalog>();

            if (usesProjectCombat == false)
                _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());

            _wolf = TestSpeciesFrom(WOLF_PATH);
            _bat = TestSpeciesFrom(BAT_PATH);
            _settings.AddSpeciesForAuthoring(_wolf);
            _settings.AddSpeciesForAuthoring(_bat);
            _pathSearch.ApplyForTests(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _networkIds = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog, _settings);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);

            WorldSeed worldSeed = new WorldSeed();
            worldSeed.Assign(seed, default(TerrainParams));
            _simulation = StartSimulation(worldSeed);
        }

        public MovementTestWorld World => _world;
        public MobBehaviourDefinition Behaviour => _wolf.Behaviour;
        public uint Tick => (uint)_world.Game.simulationTick.Value;
        public SimulationTestHost Simulation => _simulation;

        /// <summary>Сцена с настоящим боевым каталогом — для тролля и гоблина проекта.</summary>
        public static MobTestScene WithProjectCombat(int seed)
        {
            return new MobTestScene(seed, true);
        }

        public GameEntity SpawnTroll(float3 feet, float yaw)
        {
            return _mobs.Create(ProjectSpecies(TROLL_PATH), MobSpawn.At(feet, yaw).WithHome());
        }

        public GameEntity SpawnGoblin(float3 feet, float yaw)
        {
            return _mobs.Create(ProjectSpecies(GOBLIN_PATH), MobSpawn.At(feet, yaw).WithHome());
        }

        public GameEntity SpawnSpearman(float3 feet, float yaw)
        {
            return _mobs.Create(ProjectSpecies(SPEARMAN_PATH), MobSpawn.At(feet, yaw).WithHome());
        }

        public MobTestScene WithPathSearchLimit(int maxVisitedNodes)
        {
            _pathSearch.ApplyForTests(maxVisitedNodes, SEARCHES_PER_TICK);

            return this;
        }

        public MobTestScene WithBatPackAttackLimit(int limit)
        {
            _bat.WithPackAttackLimit(limit);

            return this;
        }

        public GameEntity SpawnWolf(float3 feet, float yaw)
        {
            return _mobs.Create(_wolf, MobSpawn.At(feet, yaw).WithHome());
        }

        public GameEntity SpawnBat(float3 feet, float yaw)
        {
            return _mobs.Create(_bat, MobSpawn.At(feet, yaw).WithHome());
        }

        public GameEntity CreatePack()
        {
            return new PackEntityFactory(_world.Contexts, _networkIds).Create();
        }

        /// <summary>Закрытая группа лагеря, как от спавна: участники не меняются и не смешиваются с бродячими.</summary>
        public uint CreateCamp(int attackBudget)
        {
            return new PackEntityFactory(_world.Contexts, _networkIds).CreateFixed(attackBudget).packId.Value;
        }

        public GameEntity SpawnCampTroll(float3 feet, float yaw, uint campId)
        {
            return _mobs.Create(ProjectSpecies(TROLL_PATH), MobSpawn.At(feet, yaw).WithHome().WithPack(campId).WithLeader());
        }

        public GameEntity SpawnCampGoblin(float3 feet, float yaw, uint campId)
        {
            return _mobs.Create(ProjectSpecies(GOBLIN_PATH), MobSpawn.At(feet, yaw).WithHome().WithPack(campId));
        }

        public GameEntity SpawnPackWolf(float3 feet, float yaw, uint packId)
        {
            return _mobs.Create(_wolf, MobSpawn.At(feet, yaw).WithHome().WithPack(packId));
        }

        public GameEntity SpawnPackBat(float3 feet, float yaw, uint packId)
        {
            return _mobs.Create(_bat, MobSpawn.At(feet, yaw).WithHome().WithPack(packId));
        }

        /// <summary>Волколаки в ряд мордой к −Z; лагерные: дом — место появления.</summary>
        public List<GameEntity> SpawnWolves(int count)
        {
            List<GameEntity> wolves = new List<GameEntity>(count);

            for (int index = 0; index < count; index++)
                wolves.Add(SpawnWolf(WolfFeetInRow(index), math.PI));

            return wolves;
        }

        /// <summary>Те же волколаки и номера, что у <see cref="SpawnWolves"/>, но сущности созданы с последнего.</summary>
        /// <remarks>Меняется только порядок создания в Entitas: тик, который сортирует по NetworkId, его не замечает.</remarks>
        public List<GameEntity> SpawnWolvesBackwards(int count)
        {
            uint firstNetworkId = _networkIds.Allocate();
            GameEntity[] wolves = new GameEntity[count];

            for (int index = count - 1; index >= 0; index--)
            {
                _world.Game.ReplaceNextNetworkId(firstNetworkId + (uint)index);
                wolves[index] = SpawnWolf(WolfFeetInRow(index), math.PI);
            }

            _world.Game.ReplaceNextNetworkId(firstNetworkId + (uint)count);

            return new List<GameEntity>(wolves);
        }

        public GameEntity SpawnPlayer(float3 feet)
        {
            GameEntity entity = _world.Game.CreateEntity();

            entity.AddNetworkId(_networkIds.Allocate());
            entity.isPlayer = true;
            entity.AddPosition(feet);
            entity.AddRotation(quaternion.identity);
            entity.AddCapsuleShape(PLAYER_RADIUS, PLAYER_HEIGHT);
            entity.AddHealth(PLAYER_HEALTH, PLAYER_HEALTH);
            entity.AddLastDamagedTick(0u);
            entity.AddDeathTick(0u);
            entity.AddTeamId(PLAYER_TEAM);
            entity.AddPvPEnabled(false);
            entity.AddCombatActionState(CombatActionStateMachine.Idle);
            entity.AddCombatStatuses(default(CombatStatusBuffer));

            return entity;
        }

        /// <summary>Настоящие укусы не убьют его за тест: проверяются память и очередь, а не смерть.</summary>
        public GameEntity SpawnDurablePlayer(float3 feet)
        {
            GameEntity player = SpawnPlayer(feet);
            player.ReplaceHealth(DURABLE_PLAYER_HEALTH, DURABLE_PLAYER_HEALTH);

            return player;
        }

        public string StateNameOf(GameEntity mob)
        {
            int index = mob.mobBehaviourState.StateIndex;

            return Behaviour.HasState(index) ? Behaviour.StateAt(index).Name : string.Empty;
        }

        public void RunTicks(int count)
        {
            for (int index = 0; index < count; index++)
                _simulation.RunTick();
        }

        public void Dispose()
        {
            _simulation.Dispose();
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_pathSearch);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_wolf);
            Object.DestroyImmediate(_bat);

            foreach (MobSpeciesDefinition species in _projectSpecies)
                Object.DestroyImmediate(species);
        }

        /// <remarks>Одна копия вида на сцену: свой вид по пути ищется среди уже добавленных.</remarks>
        private MobSpeciesDefinition ProjectSpecies(string path)
        {
            MobSpeciesDefinition asset = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(path);

            foreach (MobSpeciesDefinition species in _projectSpecies)
            {
                if (species.Id == asset.Id)
                    return species;
            }

            MobSpeciesDefinition copy = TestSpeciesFrom(path);
            _settings.AddSpeciesForAuthoring(copy);
            _projectSpecies.Add(copy);

            return copy;
        }

        private static MobSpeciesDefinition TestSpeciesFrom(string path)
        {
            MobSpeciesDefinition asset = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(path);
            MobSpeciesDefinition species = Object.Instantiate(asset);

            return species.WithFaction(MobFaction.Creatures);
        }

        private static float3 WolfFeetInRow(int index)
        {
            return new float3(-6.5f + index * 2f, GROUND, -1.5f - (index % 2) * 2f);
        }

        /// <remarks>Первый тик прогона — <see cref="FIRST_TICK"/> + 1.</remarks>
        private SimulationTestHost StartSimulation(WorldSeed worldSeed)
        {
            SimulationTestHost simulation = new SimulationTestHost(_world.Contexts)
                .With<IWorld>(_world)
                .With(_world.MovementSettings)
                .With(_catalog)
                .With(_settings)
                .With(_pathSearch)
                .With(_pathfinder)
                .With(worldSeed)
                .With<ICombatHistory>(new CombatHistory())
                .With(new MobBrain())
                .With(new PackEntityFactory(_world.Contexts, _networkIds))
                .With<IPackGroupRelations>(new FactionPackGroupRelations());

            simulation.StartWithout(typeof(MobSpawnFeature));
            _world.Game.ReplaceSimulationTick((int)FIRST_TICK);

            return simulation;
        }
    }
}

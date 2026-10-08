using System;
using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.MobBehaviour.Systems;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Gameplay.Features.Pack;
using _Project.Code.Shared.Gameplay.Features.Pack.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.Movement;
using Entitas;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.AI
{
    /// <summary>Мир с полом, настоящий волколак и все системы его тика в игровом порядке.</summary>
    /// <remarks>
    /// Для проверок поведения целиком: разрешения, фазы, движение, поведение, поиск путей, рулёжка — как в
    /// <c>GameplayBootstrap</c>. Тела и графы — из настоящих ассетов; тестовые копии принадлежат Creatures,
    /// чтобы проверка погони не зависела от авторинга фракций. Игрок — голая сущность бойца, его двигает тест.
    /// </remarks>
    public sealed class MobTestScene : IDisposable
    {
        public const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;

        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const uint FIRST_TICK = 1000u;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const int MAX_VISITED_NODES = 1000;
        private const int SEARCHES_PER_TICK = 8;

        private readonly MovementTestWorld _world = new MovementTestWorld();
        private readonly CombatCatalog _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
        private readonly MobSettings _settings = ScriptableObject.CreateInstance<MobSettings>();
        private readonly PathSearchSettings _pathSearch = ScriptableObject.CreateInstance<PathSearchSettings>();
        private readonly MobSpeciesDefinition _wolf;
        private readonly MobSpeciesDefinition _bat;
        private readonly NetworkIdAllocator _networkIds;
        private readonly MobEntityFactory _mobs;
        private readonly ParallelPathfinder _pathfinder;
        private readonly Systems _systems = new Systems();

        private uint _tick = FIRST_TICK;

        public MobTestScene(int seed)
        {
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _wolf = TestSpeciesFrom(WOLF_PATH);
            _bat = TestSpeciesFrom(BAT_PATH);
            _settings.AddSpeciesForAuthoring(_wolf);
            _settings.AddSpeciesForAuthoring(_bat);
            _pathSearch.ApplyForAuthoring(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _networkIds = new NetworkIdAllocator(_world.Contexts);
            _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog, _settings);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);

            WorldSeed worldSeed = new WorldSeed();
            worldSeed.Assign(seed, default(TerrainParams));
            AddSystems(worldSeed);
        }

        public MovementTestWorld World => _world;
        public MobBehaviourDefinition Behaviour => _wolf.Behaviour;
        public uint Tick => _tick;

        public MobTestScene WithPathSearchLimit(int maxVisitedNodes)
        {
            _pathSearch.ApplyForAuthoring(maxVisitedNodes, SEARCHES_PER_TICK);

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
            {
                float3 feet = new float3(-6.5f + index * 2f, GROUND, -1.5f - (index % 2) * 2f);
                wolves.Add(SpawnWolf(feet, math.PI));
            }

            return wolves;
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

        public string StateNameOf(GameEntity mob)
        {
            int index = mob.mobBehaviourState.StateIndex;

            return Behaviour.HasState(index) ? Behaviour.StateAt(index).Name : string.Empty;
        }

        public void RunTicks(int count)
        {
            for (int index = 0; index < count; index++)
            {
                _tick++;

                if (_world.Game.hasSimulationTick)
                    _world.Game.ReplaceSimulationTick((int)_tick);
                else
                    _world.Game.SetSimulationTick((int)_tick);

                _systems.Execute();
                _systems.Cleanup();
            }
        }

        public void Dispose()
        {
            _systems.TearDown();
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_pathSearch);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_wolf);
            Object.DestroyImmediate(_bat);
        }

        private static MobSpeciesDefinition TestSpeciesFrom(string path)
        {
            MobSpeciesDefinition asset = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(path);
            MobSpeciesDefinition species = Object.Instantiate(asset);

            return species.WithFaction(MobFaction.Creatures);
        }

        private void AddSystems(WorldSeed worldSeed)
        {
            MobBrain brain = new MobBrain();
            Contexts contexts = _world.Contexts;
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(contexts);

            _systems.Add(capabilities);
            _systems.Add(new RequestMobStatusesAndHealsSystem(contexts));
            _systems.Add(new AdvanceMobActionsSystem(contexts, _catalog));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(contexts));
            _systems.Add(new ApplyJumpSystem(contexts));
            _systems.Add(new ApplyGravitySystem(contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(contexts, _world, _world.MovementSettings));
            _systems.Add(new ResolveCapsuleOverlapsSystem(contexts, _world, _world.MovementSettings));
            _systems.Add(new SeparatePersonalSpacesSystem(contexts, _world, _world.MovementSettings));
            _systems.Add(new MarkGroundedSystem(contexts, _world));
            _systems.Add(new DecayPendingImpulsesSystem(contexts, _world.MovementSettings));
            _systems.Add(new RotateTowardsMoveDirectionSystem(contexts, _world.MovementSettings));
            _systems.Add(capabilities);
            _systems.Add(new NoticeMobAttackersSystem(contexts));
            _systems.Add(new SenseMobTargetsSystem(contexts, _world, _settings, brain, _catalog));
            _systems.Add(new AssignMobPacksSystem(contexts, _settings, new PackEntityFactory(contexts, _networkIds), new FactionPackGroupRelations()));
            _systems.Add(new RegisterPackTargetsSystem(contexts, _settings, brain, new FactionPackGroupRelations()));
            _systems.Add(new AssignPackAttackPermissionsSystem(contexts, _settings, brain, new FactionPackGroupRelations()));
            _systems.Add(new DecideMobBehaviourSystem(contexts, _settings, brain, worldSeed));
            _systems.Add(new StartRequestedMobAttacksSystem(contexts, _settings));
            _systems.Add(new FindRequestedPathsSystem(contexts, _pathfinder, _pathSearch, _settings));
            _systems.Add(new SteerMobsAlongPathsSystem(contexts, _world, _settings));
            _systems.Initialize();
        }
    }
}

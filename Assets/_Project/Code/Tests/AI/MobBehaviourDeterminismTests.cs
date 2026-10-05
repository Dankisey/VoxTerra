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
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <summary>Поведение воспроизводимо: тот же сид — те же решения и шаги, а решения стаи разнесены по тикам.</summary>
    /// <remarks>
    /// Прогон — стычка на плоском полу со стеной: шесть волколаков бродят у дома, игрок идёт мимо, его замечают,
    /// гонятся и кусают. Системы — в порядке игрового тика: разрешения, фазы мобов, движение, поведение,
    /// поиск путей, рулёжка. Серверный ИИ — не replay владельца: воспроизводимость нужна, чтобы жалобу
    /// «моб застрял вот тут» можно было прогнать заново по сиду и тику.
    /// </remarks>
    [TestFixture]
    public sealed class MobBehaviourDeterminismTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SEED = 20261005;
        private const int OTHER_SEED = 7;
        private const int RUN_TICKS = 100;

        /// <summary>Дольше самой длинной паузы покоя волколака (150 тиков): брожение успевает начаться у всех.</summary>
        private const int CALM_TICKS = 200;
        private const int WOLVES = 6;
        private const uint FIRST_TICK = 1000u;
        private const float PLAYER_SPEED = 3f;
        private const float FACING_MINUS_Z = math.PI;
        private const float PLAYER_RADIUS = 0.4f;
        private const float PLAYER_HEIGHT = 1.9375f;
        private const float PLAYER_HEALTH = 100f;
        private const byte PLAYER_TEAM = 0;
        private const int MAX_VISITED_NODES = 1000;
        private const int SEARCHES_PER_TICK = 8;

        [Test]
        public void TwoRunsWithTheSameSeed_MatchBitForBit()
        {
            List<string> first = RunSkirmish(SEED);
            List<string> second = RunSkirmish(SEED);

            Assert.That(second.Count, Is.EqualTo(first.Count));

            for (int tick = 0; tick < first.Count; tick++)
                Assert.That(second[tick], Is.EqualTo(first[tick]), "прогоны разошлись на тике " + tick);
        }

        [Test]
        public void AnotherSeed_SendsWanderersElsewhere()
        {
            string first = RunCalm(SEED);
            string other = RunCalm(OTHER_SEED);

            Assert.That(other, Is.Not.EqualTo(first), "сид не влияет на брожение");
        }

        [Test]
        public void IdleCreatures_DoNotAllDecideInTheSameTick()
        {
            using (Scene scene = new Scene(SEED))
            {
                List<GameEntity> wolves = scene.SpawnWolves(10);
                scene.RunTicks(1);
                int busiestTick = 0;

                for (int index = 0; index < 30; index++)
                {
                    uint[] before = NextDecisionTicksOf(wolves);
                    scene.RunTicks(1);
                    uint[] after = NextDecisionTicksOf(wolves);
                    int deciding = 0;

                    for (int wolf = 0; wolf < wolves.Count; wolf++)
                    {
                        if (after[wolf] != before[wolf])
                            deciding++;
                    }

                    busiestTick = math.max(busiestTick, deciding);
                }

                Assert.That(busiestTick, Is.LessThanOrEqualTo(2), "решения собрались в один тик");
            }
        }

        private static uint[] NextDecisionTicksOf(List<GameEntity> wolves)
        {
            uint[] ticks = new uint[wolves.Count];

            for (int index = 0; index < wolves.Count; index++)
                ticks[index] = wolves[index].mobBehaviourState.NextDecisionTick;

            return ticks;
        }

        /// <summary>Снимок каждого тика стычки строкой: точные биты позиций, направления, состояния и действия.</summary>
        private static List<string> RunSkirmish(int seed)
        {
            List<string> snapshots = new List<string>(RUN_TICKS);

            using (Scene scene = new Scene(seed))
            {
                List<GameEntity> wolves = scene.SpawnWolves(WOLVES);
                GameEntity player = scene.SpawnPlayer(new float3(-10.5f, GROUND, -9.5f));

                for (int tick = 0; tick < RUN_TICKS; tick++)
                {
                    float3 step = new float3(PLAYER_SPEED * SimulationTime.TICK_DELTA, 0f, 0f);
                    player.ReplacePosition(player.position.Value + step);
                    scene.RunTicks(1);
                    snapshots.Add(Snapshot(wolves));
                }

                bool hasChased = false;

                foreach (GameEntity wolf in wolves)
                    hasChased |= wolf.hasMobTarget;

                Assert.That(hasChased, Is.True, "прогон без погони ничего не проверяет");
            }

            return snapshots;
        }

        /// <summary>Волколаки без врагов: стоят и бродят по броскам сида. Снимок последнего тика.</summary>
        private static string RunCalm(int seed)
        {
            using (Scene scene = new Scene(seed))
            {
                List<GameEntity> wolves = scene.SpawnWolves(WOLVES);
                scene.RunTicks(CALM_TICKS);

                return Snapshot(wolves);
            }
        }

        private static string Snapshot(List<GameEntity> wolves)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();

            foreach (GameEntity wolf in wolves)
            {
                float3 position = wolf.position.Value;
                float3 direction = wolf.direction.Value;
                text.Append(math.asuint(position).ToString()).Append(math.asuint(direction).ToString())
                    .Append(wolf.mobBehaviourState.StateIndex).Append('/')
                    .Append(wolf.mobBehaviourState.NextDecisionTick).Append('/')
                    .Append(wolf.combatActionState.Value.ActionId).Append(';');
            }

            return text.ToString();
        }

        /// <summary>Мир, волколаки и системы одного прогона.</summary>
        private sealed class Scene : System.IDisposable
        {
            private readonly MovementTestWorld _world = new MovementTestWorld();
            private readonly CombatCatalog _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            private readonly MobSettings _settings = ScriptableObject.CreateInstance<MobSettings>();
            private readonly PathSearchSettings _pathSearch = ScriptableObject.CreateInstance<PathSearchSettings>();
            private readonly MobSpeciesDefinition _wolf;
            private readonly NetworkIdAllocator _networkIds;
            private readonly MobEntityFactory _mobs;
            private readonly ParallelPathfinder _pathfinder;
            private readonly Systems _systems = new Systems();
            private uint _tick = FIRST_TICK;

            public Scene(int seed)
            {
                _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
                _wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
                _settings.AddSpeciesForAuthoring(_wolf);
                _pathSearch.ApplyForAuthoring(MAX_VISITED_NODES, SEARCHES_PER_TICK);
                _networkIds = new NetworkIdAllocator(_world.Contexts);
                _mobs = new MobEntityFactory(_world.Contexts, _networkIds, _catalog);
                _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
                _world.PlaceWall(new int3(-3, GROUND, 2), new int3(3, GROUND + 2, 2), BlockType.Stone);

                WorldSeed worldSeed = new WorldSeed();
                worldSeed.Assign(seed, default(TerrainParams));
                MobBrain brain = new MobBrain();
                Contexts contexts = _world.Contexts;
                ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(contexts);

                _systems.Add(capabilities);
                _systems.Add(new AdvanceMobActionsSystem(contexts, _catalog));
                _systems.Add(capabilities);
                _systems.Add(new ApplyMoveDirectionSystem(contexts));
                _systems.Add(new ApplyJumpSystem(contexts));
                _systems.Add(new ApplyGravitySystem(contexts, _world, _world.MovementSettings));
                _systems.Add(new MoveWithVoxelCollisionSystem(contexts, _world, _world.MovementSettings));
                _systems.Add(new ResolveCapsuleOverlapsSystem(contexts, _world.MovementSettings));
                _systems.Add(new MarkGroundedSystem(contexts, _world));
                _systems.Add(new RotateTowardsMoveDirectionSystem(contexts, _world.MovementSettings));
                _systems.Add(capabilities);
                _systems.Add(new NoticeMobAttackersSystem(contexts));
                _systems.Add(new SenseMobTargetsSystem(contexts, _world, _settings, brain, _catalog));
                _systems.Add(new DecideMobBehaviourSystem(contexts, _settings, brain, worldSeed));
                _systems.Add(new StartRequestedMobAttacksSystem(contexts, _settings));
                _systems.Add(new FindRequestedPathsSystem(contexts, _pathfinder, _pathSearch));
                _systems.Add(new SteerMobsAlongPathsSystem(contexts, _settings));
                _systems.Initialize();
            }

            /// <summary>Волколаки в ряд мордой к −Z, откуда идёт игрок; лагерные: дом — место появления.</summary>
            public List<GameEntity> SpawnWolves(int count)
            {
                List<GameEntity> wolves = new List<GameEntity>(count);

                for (int index = 0; index < count; index++)
                {
                    float3 feet = new float3(-6.5f + index * 2f, GROUND, -1.5f - (index % 2) * 2f);
                    wolves.Add(_mobs.Create(_wolf, MobSpawn.At(feet, FACING_MINUS_Z).WithHome()));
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
            }
        }
    }
}

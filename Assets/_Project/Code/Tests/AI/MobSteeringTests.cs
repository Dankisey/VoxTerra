using _Project.Code.Shared.Combat;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <summary>Рулёжка: волколак идёт к точке поведения по найденному пути — в обход стен, через разрыв прыжком, без дёрганья у цели.</summary>
    /// <remarks>
    /// Волколак — настоящий <c>Wolf.asset</c> с его скоростью, прыжком и правилами пути; поведения здесь нет,
    /// точку ставит тест так же, как её ставит решение. Порядок систем повторяет игровой тик:
    /// разрешения, движение, поиск путей, рулёжка.
    /// </remarks>
    [TestFixture]
    public sealed class MobSteeringTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const int GROUND = (int)MovementTestWorld.GROUND_HEIGHT;
        private const int SURFACE = MovementTestWorld.FLAT_SURFACE_HEIGHT;
        private const uint FIRST_TICK = 100u;
        private const float FULL_SPEED = 1f;
        private const float STOP_DISTANCE = 0.5f;
        private const float CHASE_STOP_DISTANCE = 1.2f;
        private const int MAX_VISITED_NODES = 1000;
        private const int SEARCHES_PER_TICK = 8;
        private const int WALK_TICKS = 300;

        private MovementTestWorld _world;
        private CombatCatalog _catalog;
        private MobSettings _settings;
        private PathSearchSettings _pathSearch;
        private ParallelPathfinder _pathfinder;
        private MobEntityFactory _mobs;
        private MobSpeciesDefinition _wolf;
        private Systems _systems;
        private uint _tick;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            Assert.That(_wolf, Is.Not.Null, WOLF_PATH);

            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_wolf);
            _pathSearch = ScriptableObject.CreateInstance<PathSearchSettings>();
            _pathSearch.ApplyForAuthoring(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _settings);

            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts);
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts));
            _systems.Add(new ApplyJumpSystem(_world.Contexts));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            _systems.Add(new RotateTowardsMoveDirectionSystem(_world.Contexts, _world.MovementSettings));
            _systems.Add(new FindRequestedPathsSystem(_world.Contexts, _pathfinder, _pathSearch, _settings));
            _systems.Add(new SteerMobsAlongPathsSystem(_world.Contexts, _world, _settings));
            _systems.Initialize();
            _tick = FIRST_TICK;
        }

        [TearDown]
        public void TearDown()
        {
            _systems.TearDown();
            _pathfinder.Dispose();
            _world.Dispose();
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_pathSearch);
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void Wolf_WalksAroundAWallToItsGoal()
        {
            _world.PlaceWall(new int3(4, GROUND, -6), new int3(4, GROUND + 2, 6), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(9.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "волколак так и не дошёл");
            Assert.That(math.distance(wolf.position.Value.xz, goal.xz), Is.LessThan(STOP_DISTANCE + 0.3f));
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f));
        }

        [Test]
        public void Wolf_JumpsTheGapOnItsPath()
        {
            int jumpBlocks = _wolf.ToPathAgent().JumpBlocks;
            const int takeoffX = 2;
            int landingX = takeoffX + jumpBlocks;

            // Прыжок пути меряется от клетки отрыва до клетки приземления: разрыв между ними на блок короче.
            // Ров во всю тестовую сетку — обойти его негде, за краем сетки мир отвечает камнем.
            _world.PlaceWall(new int3(takeoffX + 1, SURFACE - 4, -32), new int3(landingX - 1, SURFACE, 63), BlockType.Air);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(landingX + 4.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE);
            float highest = wolf.position.Value.y;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                highest = math.max(highest, wolf.position.Value.y);

            }

            Assert.That(highest, Is.GreaterThan(GROUND + 0.5f), "через разрыв перешёл без прыжка");
            Assert.That(wolf.isMobArrived, Is.True, "волколак не дошёл до точки за разрывом");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "упал в ров вместо прыжка");
        }

        [Test]
        public void UnreachableGoal_StopsAtTheNearestPlace_WithoutSearchingAgainAndAgain()
        {
            _world.PlaceWall(new int3(3, SURFACE - 4, -32), new int3(8, SURFACE, 63), BlockType.Air);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(12.5f, GROUND, 0.5f), FULL_SPEED, STOP_DISTANCE);

            RunTicks(60);
            uint firstFoundAtTick = wolf.path.FoundAtTick;
            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.False);
            Assert.That(wolf.isMobArrived, Is.True, "ближе подойти нельзя — это и есть «дошёл»");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "сорвался в ров");
            Assert.That(wolf.path.FoundAtTick, Is.EqualTo(firstFoundAtTick), "стоящий у края ищет путь заново");
        }

        /// <remarks>
        /// Путь опускает цель в воздухе до земли под ней; дойдя до конца пути, существо стоит под целью.
        /// Требуй «дошёл» той же высоты — оно стояло бы там вечно, и возврат домой не кончался бы.
        /// </remarks>
        [Test]
        public void GoalAboveTheGround_CountsAsReachedUnderIt()
        {
            _world.AddAirLayerAbove();
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(6.5f, GROUND + 5f, 0.5f), FULL_SPEED, STOP_DISTANCE);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "стоит под целью и не считает себя дошедшим");
            Assert.That(math.distance(wolf.position.Value.xz, new float2(6.5f, 0.5f)), Is.LessThan(STOP_DISTANCE + 0.3f));
        }

        /// <remarks>Отзыв КП3 2026-10-05: волк стоял у уступа в 2 блока, на который игрок залезает подтягиванием.</remarks>
        [Test]
        public void Wolf_JumpsOntoATwoBlockLedge()
        {
            _world.PlaceWall(new int3(4, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(7.5f, GROUND + 2, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.True, "путь не знает прыжка на уступ");
            Assert.That(wolf.isMobArrived, Is.True, "не забрался на уступ");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f));
        }

        /// <remarks>
        /// Отзыв 2026-10-05: волк «подлетал сразу после подъёма». Цель на уступе — ближе торможения, и волк прыгал
        /// на 15% скорости, не долетая; вскарабкавшись, он стоял на краю, по горизонтали ещё у отрыва, и прыгал снова.
        /// </remarks>
        [TestCase(4.5f, CHASE_STOP_DISTANCE)]
        [TestCase(5.5f, CHASE_STOP_DISTANCE)]
        [TestCase(7.5f, STOP_DISTANCE)]
        public void Wolf_ClimbsATwoBlockLedge_WithOneJump(float targetX, float stopDistance)
        {
            _world.PlaceWall(new int3(4, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(targetX, GROUND + 2, 0.5f), FULL_SPEED, stopDistance);
            // На подъёме ступни на тик касаются верха уступа и снова отрываются — это тот же прыжок, а не новый.
            float takeoffSpeed = _wolf.JumpSpeed * 0.5f;
            int jumps = 0;
            bool wasGrounded = wolf.isGrounded;

            for (int index = 0; index < WALK_TICKS; index++)
            {
                RunTicks(1);
                bool hasTakenOff = wasGrounded && wolf.isGrounded == false && wolf.velocity.Value.y > takeoffSpeed;

                if (hasTakenOff)
                    jumps++;

                wasGrounded = wolf.isGrounded;
            }

            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f), "не забрался на уступ");
            Assert.That(jumps, Is.EqualTo(1), "прыгал на уступ больше одного раза");
        }

        /// <remarks>
        /// Отзыв 2026-10-05: волк цеплялся за угол стены. Точка поворота засчитывается за 0.35 м, а между боком волка
        /// и стеной у неё 5 см: срезав поворот, он упирался в угол, полз вдоль стены и искал путь заново.
        /// </remarks>
        [TestCase(6.5f, 4.5f)]
        [TestCase(2.5f, 4.5f)]
        [TestCase(4.5f, 2.5f)]
        public void Wolf_TurnsAroundAWallCorner_WithoutCatchingOnIt(float startZ, float targetZ)
        {
            _world.PlaceWall(new int3(4, GROUND, 0), new int3(5, GROUND + 2, 8), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(3.5f, GROUND, startZ));
            float3 goal = new float3(8.5f, GROUND, targetZ);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE);
            RunTicks(5);
            Assert.That(wolf.hasPath, Is.True, "начальный путь не найден");
            uint firstFoundAtTick = wolf.path.FoundAtTick;

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "не дошёл за угол");
            Assert.That(wolf.path.FoundAtTick, Is.EqualTo(firstFoundAtTick), "упёрся в угол и искал путь заново");
        }

        /// <remarks>
        /// Отзыв 2026-10-05 со снимком: игрок на уступе в 2 блока прямо над волком, подпись «Chase · arrived · reaches goal».
        /// «Дошёл» допускал 2 м по высоте, волк под игроком считал себя пришедшим и не прыгал.
        /// </remarks>
        [Test]
        public void GoalOnALedgeRightAbove_IsNotReachedFromBelow()
        {
            _world.PlaceWall(new int3(3, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(1.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(3.5f, GROUND + 2, 0.5f), FULL_SPEED, CHASE_STOP_DISTANCE);
            RunTicks(WALK_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f), "стоит под целью или подлетает вместо прыжка на уступ");
        }

        /// <remarks>
        /// Отзыв 2026-10-05: мышь «забагалась и крутилась в одной точке», хотя путь был. Мышь держит постоянную высоту
        /// от места появления (высота над рельефом — шаг 10), и над низиной точки пути оказывались глубже допуска «на уровне»:
        /// не засчитывались, а направление к точке прямо под мышью дёргалось каждый тик.
        /// </remarks>
        [Test]
        public void Bat_CrossesALowlandToAGoalBelowItsFlightHeight()
        {
            MobSpeciesDefinition bat = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(BAT_PATH);
            _settings.AddSpeciesForAuthoring(bat);
            _world.PlaceWall(new int3(3, SURFACE - 3, -32), new int3(12, SURFACE, 63), BlockType.Air);
            GameEntity flyer = _mobs.Create(bat, MobSpawn.At(new float3(0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            float3 goal = new float3(9.5f, GROUND - 4, 0.5f);
            flyer.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE);

            RunTicks(WALK_TICKS);

            Assert.That(math.distance(flyer.position.Value.xz, goal.xz), Is.LessThan(STOP_DISTANCE + 0.5f), "не долетела до точки над низиной");
            Assert.That(flyer.isMobArrived, Is.True);
        }

        [Test]
        public void ThreeBlockLedge_IsOutOfTheWolfsReach()
        {
            _world.PlaceWall(new int3(4, GROUND, -32), new int3(12, GROUND + 2, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(7.5f, GROUND + 3, 0.5f), FULL_SPEED, STOP_DISTANCE);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.False);
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "залез туда, куда не должен");
        }

        [Test]
        public void Wolf_StandsWithoutAGoal()
        {
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 start = wolf.position.Value;

            RunTicks(30);

            Assert.That(math.distance(wolf.position.Value.xz, start.xz), Is.LessThan(0.001f));
            Assert.That(wolf.direction.Value, Is.EqualTo(float3.zero));
        }

        /// <remarks>
        /// Та же жалоба, что у отладочного водителя (журнал локомоции, 2026-09-29): у медленной цели существо
        /// без разгона и зазора стартовало и вставало десятки раз в секунду. Цель идёт 1 м/с, 12 с.
        /// </remarks>
        [Test]
        public void FollowingASlowlyWalkingTarget_DoesNotStutter()
        {
            const float targetSpeed = 1f;
            const int ticks = 360;
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 target = new float3(3.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(target, FULL_SPEED, CHASE_STOP_DISTANCE);
            float maxShareChange = _wolf.Acceleration / _wolf.MoveSpeed * SimulationTime.TICK_DELTA + 0.0001f;
            float previousShare = 0f;
            bool wasMoving = false;
            int startsAndStops = 0;

            for (int index = 0; index < ticks; index++)
            {
                target.z += targetSpeed * SimulationTime.TICK_DELTA;
                wolf.ReplaceMobMoveGoal(target, FULL_SPEED, CHASE_STOP_DISTANCE);
                RunTicks(1);

                float share = wolf.mobSteering.SpeedShare;
                bool isMoving = share > 0f;

                if (isMoving != wasMoving)
                    startsAndStops++;

                Assert.That(share - previousShare, Is.LessThanOrEqualTo(maxShareChange), "разгон резче настроенного");
                previousShare = share;
                wasMoving = isMoving;
            }

            Assert.That(startsAndStops, Is.LessThanOrEqualTo(4), "волколак дёргается за медленной целью");
            Assert.That(math.distance(wolf.position.Value.xz, target.xz), Is.LessThan(CHASE_STOP_DISTANCE + _wolf.RestartMargin + 0.5f));
        }

        [Test]
        public void RetreatAfterRunning_KeepsTheEnemyAheadAndLimitsBackwardSpeed()
        {
            const float RETREAT_SHARE = 0.4f;
            const float FAR_DISTANCE = 20f;
            const float ENEMY_DISTANCE = 5f;
            const float TOLERANCE = 0.0001f;
            const int RUN_TICKS = 30;
            const int RETREAT_TICKS = 90;
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE), FULL_SPEED, STOP_DISTANCE);
            RunTicks(RUN_TICKS);
            Assert.That(math.length(wolf.direction.Value), Is.GreaterThan(FULL_SPEED - TOLERANCE), "до отхода волк действительно бежал");
            float3 enemy = wolf.position.Value + new float3(0f, 0f, ENEMY_DISTANCE);
            wolf.AddMobLookGoal(enemy, true);
            wolf.ReplaceMobMoveGoal(wolf.position.Value - new float3(0f, 0f, FAR_DISTANCE), RETREAT_SHARE, STOP_DISTANCE);
            int retreatTicks = 0;

            for (int tick = 0; tick < RETREAT_TICKS; tick++)
            {
                RunTicks(1);
                bool isRetreating = wolf.direction.Value.z < -TOLERANCE;

                if (isRetreating == false)
                    continue;

                retreatTicks++;
                Assert.That(math.length(wolf.direction.Value), Is.LessThanOrEqualTo(RETREAT_SHARE + TOLERANCE), "отход не должен сохранять скорость прежнего бега");
                float3 forward = math.mul(wolf.rotation.Value, math.forward());
                Assert.That(forward.z, Is.GreaterThan(FULL_SPEED - TOLERANCE), "волк не подставляет спину врагу");
            }

            Assert.That(retreatTicks, Is.GreaterThan(0), "волк действительно отступал");
            Assert.That(math.length(wolf.direction.Value), Is.GreaterThan(RETREAT_SHARE - TOLERANCE), "отход не режется остатком скорости для разворота");
        }

        private GameEntity CreateWolf(float3 feet)
        {
            GameEntity wolf = _mobs.Create(_wolf, MobSpawn.At(feet, 0f));
            RunTicks(2);

            return wolf;
        }

        private void RunTicks(int ticks)
        {
            for (int index = 0; index < ticks; index++)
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
    }
}

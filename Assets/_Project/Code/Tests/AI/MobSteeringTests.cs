using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Mob.Systems;
using _Project.Code.Shared.Gameplay.Features.MobSteering.Systems;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.Gameplay.Features.Navigation.Systems;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using _Project.Code.Tests.Movement;
using Entitas;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.AI
{
    /// <remarks>
    /// Волколак — настоящий <c>Wolf.asset</c>; поведения нет, точку ставит тест так же, как её ставит решение.
    /// Порядок систем повторяет игровой тик.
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
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _wolf = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(WOLF_PATH);
            Assert.That(_wolf, Is.Not.Null, WOLF_PATH);

            _settings = ScriptableObject.CreateInstance<MobSettings>();
            _settings.AddSpeciesForAuthoring(_wolf);
            _pathSearch = ScriptableObject.CreateInstance<PathSearchSettings>();
            _pathSearch.ApplyForTests(MAX_VISITED_NODES, SEARCHES_PER_TICK);
            _pathfinder = new ParallelPathfinder(_world.Store, _world.BlockTables, _world.PathGraph);
            _mobs = new MobEntityFactory(_world.Contexts, new NetworkIdAllocator(_world.Contexts), _catalog, _settings);

            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts, _catalog);
            _systems = new Systems();
            _systems.Add(capabilities);
            _systems.Add(new AdvanceMobActionsSystem(_world.Contexts, _catalog, _settings));
            _systems.Add(capabilities);
            _systems.Add(new ApplyMoveDirectionSystem(_world.Contexts));
            _systems.Add(new ApplyJumpSystem(_world.Contexts));
            _systems.Add(new ApplyGravitySystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MoveWithVoxelCollisionSystem(_world.Contexts, _world, _world.MovementSettings));
            _systems.Add(new MarkGroundedSystem(_world.Contexts, _world));
            _systems.Add(new RotateTowardsMoveDirectionSystem(_world.Contexts, _world.MovementSettings, _catalog));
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
            _world.PlaceBlocksInBox(new int3(4, GROUND, -6), new int3(4, GROUND + 2, 6), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(9.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);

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
            _world.PlaceBlocksInBox(new int3(takeoffX + 1, SURFACE - 4, -32), new int3(landingX - 1, SURFACE, 63), BlockType.Air);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(landingX + 4.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);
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
            _world.PlaceBlocksInBox(new int3(3, SURFACE - 4, -32), new int3(8, SURFACE, 63), BlockType.Air);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(12.5f, GROUND, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(60);
            uint firstFoundAtTick = wolf.path.FoundAtTick;
            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.False);
            Assert.That(wolf.isMobArrived, Is.True, "ближе подойти нельзя — это и есть «дошёл»");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND).Within(0.01f), "сорвался в ров");
            Assert.That(wolf.path.FoundAtTick, Is.EqualTo(firstFoundAtTick), "стоящий у края ищет путь заново");
        }

        /// <remarks>
        /// Путь опускает цель в воздухе до земли под ней: требуй «дошёл» той же высоты — существо стояло бы
        /// под целью вечно, и возврат домой не кончался бы.
        /// </remarks>
        [Test]
        public void GoalAboveTheGround_CountsAsReachedUnderIt()
        {
            _world.AddAirLayerAbove();
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(6.5f, GROUND + 5f, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "стоит под целью и не считает себя дошедшим");
            Assert.That(math.distance(wolf.position.Value.xz, new float2(6.5f, 0.5f)), Is.LessThan(STOP_DISTANCE + 0.3f));
        }

        /// <remarks>На уступ, на который игрок залезает подтягиванием, волк обязан попасть прыжком.</remarks>
        [Test]
        public void Wolf_JumpsOntoATwoBlockLedge()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 goal = new float3(7.5f, GROUND + 2, 0.5f);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(wolf.path.ReachesGoal, Is.True, "путь не знает прыжка на уступ");
            Assert.That(wolf.isMobArrived, Is.True, "не забрался на уступ");
            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f));
        }

        /// <remarks>
        /// Цель на уступе — ближе торможения: тормозя, волк прыгал бы на малой доле скорости, не долетая, а вскарабкавшись,
        /// стоял бы на краю, по горизонтали ещё у отрыва, и прыгал снова.
        /// </remarks>
        [TestCase(4.5f, CHASE_STOP_DISTANCE)]
        [TestCase(5.5f, CHASE_STOP_DISTANCE)]
        [TestCase(7.5f, STOP_DISTANCE)]
        public void Wolf_ClimbsATwoBlockLedge_WithOneJump(float targetX, float stopDistance)
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(targetX, GROUND + 2, 0.5f), FULL_SPEED, stopDistance, false);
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
        /// Допуск точки поворота больше зазора между боком волка и стеной у неё: срезав поворот,
        /// он упирался бы в угол, полз вдоль стены и искал путь заново.
        /// </remarks>
        [TestCase(6.5f, 4.5f)]
        [TestCase(2.5f, 4.5f)]
        [TestCase(4.5f, 2.5f)]
        public void Wolf_TurnsAroundAWallCorner_WithoutCatchingOnIt(float startZ, float targetZ)
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, 0), new int3(5, GROUND + 2, 8), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(3.5f, GROUND, startZ));
            float3 goal = new float3(8.5f, GROUND, targetZ);
            wolf.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);
            RunTicks(5);
            Assert.That(wolf.hasPath, Is.True, "начальный путь не найден");
            uint firstFoundAtTick = wolf.path.FoundAtTick;

            RunTicks(WALK_TICKS);

            Assert.That(wolf.isMobArrived, Is.True, "не дошёл за угол");
            Assert.That(wolf.path.FoundAtTick, Is.EqualTo(firstFoundAtTick), "упёрся в угол и искал путь заново");
        }

        /// <remarks>
        /// Игрок на уступе прямо над волком. С допуском «дошёл» по высоте не меньше уступа волк под игроком
        /// считал бы себя пришедшим и не прыгал.
        /// </remarks>
        [Test]
        public void GoalOnALedgeRightAbove_IsNotReachedFromBelow()
        {
            _world.PlaceBlocksInBox(new int3(3, GROUND, -32), new int3(12, GROUND + 1, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(1.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(3.5f, GROUND + 2, 0.5f), FULL_SPEED, CHASE_STOP_DISTANCE, false);
            RunTicks(WALK_TICKS);

            Assert.That(wolf.position.Value.y, Is.EqualTo(GROUND + 2).Within(0.01f), "стоит под целью или подлетает вместо прыжка на уступ");
        }

        /// <remarks>
        /// Мышь держит постоянную высоту от места появления, и над низиной точки пути оказываются глубже допуска
        /// «на уровне»: незасчитанные, они дёргали бы направление к точке прямо под мышью каждый тик.
        /// </remarks>
        [Test]
        public void Bat_CrossesALowlandToAGoalBelowItsFlightHeight()
        {
            MobSpeciesDefinition bat = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(BAT_PATH);
            _settings.AddSpeciesForAuthoring(bat);
            _world.PlaceBlocksInBox(new int3(3, SURFACE - 3, -32), new int3(12, SURFACE, 63), BlockType.Air);
            GameEntity flyer = _mobs.Create(bat, MobSpawn.At(new float3(0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            float3 goal = new float3(9.5f, GROUND - 4, 0.5f);
            flyer.AddMobMoveGoal(goal, FULL_SPEED, STOP_DISTANCE, false);

            RunTicks(WALK_TICKS);

            Assert.That(math.distance(flyer.position.Value.xz, goal.xz), Is.LessThan(STOP_DISTANCE + 0.5f), "не долетела до точки над низиной");
            Assert.That(flyer.isMobArrived, Is.True);
        }

        [Test]
        public void ThreeBlockLedge_IsOutOfTheWolfsReach()
        {
            _world.PlaceBlocksInBox(new int3(4, GROUND, -32), new int3(12, GROUND + 2, 63), BlockType.Stone);
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            wolf.AddMobMoveGoal(new float3(7.5f, GROUND + 3, 0.5f), FULL_SPEED, STOP_DISTANCE, false);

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
        /// Без разгона и зазора у медленной цели существо стартовало бы и вставало десятки раз в секунду.
        /// </remarks>
        [Test]
        public void FollowingASlowlyWalkingTarget_DoesNotStutter()
        {
            const float targetSpeed = 1f;
            const int ticks = 360;
            GameEntity wolf = CreateWolf(new float3(0.5f, GROUND, 0.5f));
            float3 target = new float3(3.5f, GROUND, 0.5f);
            wolf.AddMobMoveGoal(target, FULL_SPEED, CHASE_STOP_DISTANCE, false);
            float maxShareChange = _wolf.Acceleration / _wolf.MoveSpeed * SimulationTime.TICK_DELTA + 0.0001f;
            float previousShare = 0f;
            bool wasMoving = false;
            int startsAndStops = 0;

            for (int index = 0; index < ticks; index++)
            {
                target.z += targetSpeed * SimulationTime.TICK_DELTA;
                wolf.ReplaceMobMoveGoal(target, FULL_SPEED, CHASE_STOP_DISTANCE, false);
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
            wolf.AddMobMoveGoal(wolf.position.Value + new float3(0f, 0f, FAR_DISTANCE), FULL_SPEED, STOP_DISTANCE, false);
            RunTicks(RUN_TICKS);
            Assert.That(math.length(wolf.direction.Value), Is.GreaterThan(FULL_SPEED - TOLERANCE), "до отхода волк действительно бежал");
            float3 enemy = wolf.position.Value + new float3(0f, 0f, ENEMY_DISTANCE);
            wolf.AddMobLookGoal(enemy, true);
            wolf.ReplaceMobMoveGoal(wolf.position.Value - new float3(0f, 0f, FAR_DISTANCE), RETREAT_SHARE, STOP_DISTANCE, false);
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

        /// <remarks>Медленный поворот тролля показывает любое метание курса рулёжки: быстрый моб его прячет.</remarks>
        [TestCase(6.5f, 6.5f)]
        [TestCase(2.5f, 9.5f)]
        [TestCase(9.5f, 2.5f)]
        public void Troll_TurnsAroundAWallCorner_WithoutShakingItsCourse(float startZ, float targetZ)
        {
            const float TURN_NOISE = 0.002f;
            MobSpeciesDefinition trollSpecies = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>("Assets/_Project/Settings/Mobs/Species/Troll.asset");
            _settings.AddSpeciesForAuthoring(trollSpecies);
            _world.PlaceBlocksInBox(new int3(6, GROUND, -4), new int3(8, GROUND + 4, 6), BlockType.Stone);
            GameEntity troll = _mobs.Create(trollSpecies, MobSpawn.At(new float3(1.5f, GROUND, startZ), 0f));
            RunTicks(2);
            troll.AddMobMoveGoal(new float3(14.5f, GROUND, targetZ), FULL_SPEED, STOP_DISTANCE, false);
            float previousYaw = MovementStepYaw(troll);
            float previousTurn = 0f;
            int reversals = 0;
            System.Text.StringBuilder trace = new System.Text.StringBuilder();

            for (int tick = 0; tick < WALK_TICKS * 2; tick++)
            {
                RunTicks(1);
                float yaw = MovementStepYaw(troll);
                float turn = Mathf.DeltaAngle(previousYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                bool isTurning = Mathf.Abs(turn) > TURN_NOISE;
                bool isReversal = isTurning && Mathf.Abs(previousTurn) > TURN_NOISE && Mathf.Sign(turn) != Mathf.Sign(previousTurn);

                if (isReversal)
                {
                    reversals++;
                    trace.Append(" t" + tick + " pos" + troll.position.Value.xz + " dir" + troll.direction.Value.xz);
                }

                if (isTurning)
                    previousTurn = turn;

                previousYaw = yaw;
            }

            Assert.That(troll.isMobArrived, Is.True, "не дошёл за угол");
            Assert.That(reversals, Is.LessThanOrEqualTo(2), "курс метался:" + trace);
        }

        [TestCase(3f, 4f)]
        [TestCase(5f, 6f)]
        [TestCase(2.5f, 2f)]
        public void Troll_ChasingATargetThatCirclesIt_DoesNotShakeItsCourse(float radius, float speed)
        {
            const float TURN_NOISE = 0.002f;
            const float CHASE_STOP = 3f;
            MobSpeciesDefinition trollSpecies = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>("Assets/_Project/Settings/Mobs/Species/Troll.asset");
            _settings.AddSpeciesForAuthoring(trollSpecies);
            GameEntity troll = _mobs.Create(trollSpecies, MobSpawn.At(new float3(0.5f, GROUND, 0.5f), 0f));
            RunTicks(2);
            float angle = 0f;
            float previousYaw = MovementStepYaw(troll);
            float previousTurn = 0f;
            int reversals = 0;
            System.Text.StringBuilder trace = new System.Text.StringBuilder();

            for (int tick = 0; tick < WALK_TICKS * 2; tick++)
            {
                angle += speed / radius * SimulationTime.TICK_DELTA;
                float3 center = troll.position.Value;
                float3 target = center + new float3(math.sin(angle) * radius, 0f, math.cos(angle) * radius);
                target.y = GROUND;
                troll.ReplaceMobMoveGoal(target, FULL_SPEED, CHASE_STOP, false);

                if (troll.hasMobLookGoal)
                    troll.ReplaceMobLookGoal(target, false);
                else
                    troll.AddMobLookGoal(target, false);

                RunTicks(1);
                float yaw = MovementStepYaw(troll);
                float turn = Mathf.DeltaAngle(previousYaw * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                bool isTurning = Mathf.Abs(turn) > TURN_NOISE;
                bool isReversal = isTurning && Mathf.Abs(previousTurn) > TURN_NOISE && Mathf.Sign(turn) != Mathf.Sign(previousTurn);

                if (isReversal)
                {
                    reversals++;
                    trace.Append(" t" + tick + " dir" + troll.direction.Value.xz + " turn" + turn.ToString("F3"));
                }

                if (isTurning)
                    previousTurn = turn;

                previousYaw = yaw;
            }

            Assert.That(reversals, Is.LessThanOrEqualTo(2), "курс метался:" + trace);
        }

        private static float MovementStepYaw(GameEntity mob)
        {
            float3 forward = math.mul(mob.rotation.Value, math.forward());

            return math.atan2(forward.x, forward.z);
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

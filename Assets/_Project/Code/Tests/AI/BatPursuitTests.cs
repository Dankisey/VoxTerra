using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class BatPursuitTests
    {
        private const int SEED = 2207;
        private const float CENTER = 0.5f;
        private const float HIGH_SURFACE_ABOVE_GROUND = 8.5f;
        private const float WAIT_DISTANCE = 4f;
        private const float HIGH_ABOVE_ENEMY = 10f;
        private const int SETTLE_TICKS = 900;
        private const int LEDGE_TICKS = 450;
        private const int TARGET_SHIFT_TICKS = 12;
        private const float TARGET_SHIFT = 1.5f;
        private const int LEDGE_HEIGHT = 3;
        private const int LEDGE_START_X = 4;
        private const int LEDGE_END_X = 30;
        private const int LEDGE_HALF_WIDTH = 12;
        private const float ENEMY_ON_LEDGE_X = 12.5f;
        private const int DESCENT_TICKS = 300;
        private const float LOW_ABOVE_ENEMY = 1f;
        private const int DRIVEN_GOAL_TICKS = 300;
        private const float MAX_DESCENT_TURN_DEGREES = 30f;
        private const float MAX_ALIGNMENT_TURN_DEGREES = 90f;
        private const float WAIT_DISTANCE_SLACK = 0.2f;
        private const float DESCENT_END_MARGIN = 0.5f;
        private const float WAITERS_APART = 1f;
        private const float FAR_ENEMY_DISTANCE = 8f;
        private const float FINAL_POINT_OFFSET = 0.2f;
        private const float ARRIVAL_STOP_DISTANCE = 0.3f;
        private const float RAISED_STOP_DISTANCE = 0.1f;
        private const int ARRIVAL_TICKS = 30;
        private const float HEIGHT_CHANGE = 1.2f;
        private const int HEIGHT_CHANGE_TICKS = 90;

        [Test]
        public void FlyingWaiter_AimsAtTheWaitHeightAboveTheEnemyNotItsOwnHeight()
        {
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            MobSituation situation = WaitingSituation(new float3(0f, HIGH_ABOVE_ENEMY, -WAIT_DISTANCE - 2f), isFlying: true);
            MobDecision decision = new MobDecision();

            activity.Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal.y, Is.EqualTo(situation.TargetPosition.y + activity.FlyingWaitHeight), "Высота ожидания считается от врага, а не от себя");
        }

        [Test]
        public void FlyingWaiter_AtTheWaitDistanceButTooHigh_KeepsMovingDown()
        {
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            MobSituation situation = WaitingSituation(new float3(0f, HIGH_ABOVE_ENEMY, -WAIT_DISTANCE), isFlying: true);
            MobDecision decision = new MobDecision();

            activity.Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo), "Летун на нужной дистанции, но высоко, не останавливается");
            Assert.That(decision.Goal.y, Is.EqualTo(situation.TargetPosition.y + activity.FlyingWaitHeight));
        }

        [Test]
        public void WalkingWaiter_KeepsItsOwnHeight()
        {
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            MobSituation situation = WaitingSituation(new float3(0f, 2f, -WAIT_DISTANCE - 2f), isFlying: false);
            MobDecision decision = new MobDecision();

            activity.Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal.y, Is.EqualTo(situation.Position.y), "Наземному высоту даёт земля под путём");
        }

        [Test]
        public void FlyingChaser_ApproachesItsOwnPointBesideTheEnemy()
        {
            ChaseActivityData activity = new ChaseActivityData();
            MobSituation situation = WaitingSituation(new float3(-3f, HIGH_ABOVE_ENEMY, -3f), isFlying: true);
            MobDecision decision = new MobDecision();

            activity.Act(situation, ref decision);

            float3 side = math.normalize(new float3(-3f, 0f, -3f));
            float3 expected = situation.TargetPosition + side * activity.StopDistance;
            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(math.distance(decision.Goal, expected), Is.LessThan(0.001f), "Точка подлёта лежит на стороне мыши");
            Assert.That(decision.StopDistance, Is.EqualTo(activity.FlyingStopDistance));
        }

        [Test]
        public void GoalAwayFromTheEnemy_KeepsItsExactHeightWithoutTheBodyLift()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND, CENTER), 0f);
            bat.RemoveMobBehaviourState();
            GameEntity player = scene.SpawnPlayer(new float3(CENTER, MobTestScene.GROUND, CENTER + WAIT_DISTANCE));
            float3 waitPoint = new float3(CENTER + WAIT_DISTANCE, MobTestScene.GROUND + 2f, CENTER + WAIT_DISTANCE);
            bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            bat.AddMobMoveGoal(waitPoint, 1f, 0.3f, false);

            for (int tick = 0; tick < DRIVEN_GOAL_TICKS; tick++)
            {
                bat.ReplaceMobMoveGoal(new float3(waitPoint.x, bat.position.Value.y, waitPoint.z), 1f, 0.3f, false);
                scene.RunTicks(1);
            }

            Assert.That(bat.position.Value.y, Is.LessThan(MobTestScene.GROUND + HIGH_ABOVE_ENEMY), "Точка на своей высоте не должна поднимать мышь на 0.5 м за каждый путь");
            Assert.That(bat.position.Value.y, Is.EqualTo(MobTestScene.GROUND + 1.5f).Within(FlightNavigationSettings.Default.LevelTolerance), "Цель не у врага — высота точки без надбавки тела");
        }

        [Test]
        public void WaitingBats_SettleAtTheirWaitHeightWithoutClimbing()
        {
            using MobTestScene scene = new MobTestScene(SEED).WithBatPackAttackLimit(1);
            scene.World.AddAirLayerAbove();
            GameEntity player = scene.SpawnPlayer(new float3(1.5f, MobTestScene.GROUND, 2.5f));
            List<GameEntity> bats = new List<GameEntity>
            {
                scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + HIGH_SURFACE_ABOVE_GROUND, CENTER), 0f),
                scene.SpawnBat(new float3(2.5f, MobTestScene.GROUND + HIGH_SURFACE_ABOVE_GROUND, CENTER), 0f)
            };
            float startHeight = bats[0].position.Value.y;
            float highest = startHeight;

            for (int tick = 0; tick < SETTLE_TICKS; tick++)
            {
                scene.RunTicks(1);

                foreach (GameEntity bat in bats)
                    highest = math.max(highest, bat.position.Value.y);
            }

            float waitHeight = player.position.Value.y + new WaitForAttackActivityData().FlyingWaitHeight;
            float allowedTop = waitHeight + 0.5f + FlightNavigationSettings.Default.LevelTolerance;
            Assert.That(highest, Is.LessThanOrEqualTo(startHeight + FlightNavigationSettings.Default.LevelTolerance), "Ожидающая мышь не набирает высоту храповиком");

            foreach (GameEntity bat in bats)
            {
                string state = scene.StateNameOf(bat);
                Assert.That(bat.position.Value.y, Is.LessThanOrEqualTo(allowedTop), "Мышь в состоянии " + state + " осталась над врагом");
                Assert.That(bat.position.Value.y, Is.GreaterThan(player.position.Value.y), "Мышь не садится на землю");
            }
        }

        [Test]
        public void MovingEnemyBehindALedge_BatClimbsOverItDespiteFrequentNewPaths()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            int3 ledgeFrom = new int3(LEDGE_START_X, MobTestScene.GROUND, -LEDGE_HALF_WIDTH);
            int3 ledgeTo = new int3(LEDGE_END_X, MobTestScene.GROUND + LEDGE_HEIGHT - 1, LEDGE_HALF_WIDTH);
            scene.World.PlaceBlocksInBox(ledgeFrom, ledgeTo, BlockType.Stone);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND, CENTER), 0f);
            bat.RemoveMobBehaviourState();
            float3 enemyFeet = new float3(ENEMY_ON_LEDGE_X, MobTestScene.GROUND + LEDGE_HEIGHT, CENTER);
            GameEntity player = scene.SpawnPlayer(enemyFeet);
            bat.AddMobTarget(player.networkId.Value, enemyFeet, scene.Tick, false);
            bat.AddMobMoveGoal(enemyFeet, 1f, 1.2f, false);
            float farthest = bat.position.Value.x;

            for (int tick = 0; tick < LEDGE_TICKS; tick++)
            {
                // Враг шагает туда-обратно дальше RepathDistance: путь устаревает и ищется заново каждые RepathTicks.
                bool isShifted = tick / TARGET_SHIFT_TICKS % 2 == 1;
                float3 feet = enemyFeet + new float3(0f, 0f, isShifted ? TARGET_SHIFT : -TARGET_SHIFT);
                player.ReplacePosition(feet);
                bat.ReplaceMobTarget(player.networkId.Value, feet, scene.Tick, false);
                bat.ReplaceMobMoveGoal(feet, 1f, 1.2f, false);
                scene.RunTicks(1);
                farthest = math.max(farthest, bat.position.Value.x);
            }

            Assert.That(farthest, Is.GreaterThan(LEDGE_START_X + 2f), "Мышь так и не перелетела край уступа");
            Assert.That(bat.position.Value.y, Is.GreaterThan(MobTestScene.GROUND + LEDGE_HEIGHT), "Над уступом мышь держится выше его верха");
        }

        [Test]
        public void SeveralBatsAboveOneEnemy_DescendTogetherToTheirOwnPoints()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.AddAirLayerAbove();
            GameEntity player = scene.SpawnPlayer(new float3(CENTER, MobTestScene.GROUND, 3.5f));
            float[] columns = { -2.5f, -0.5f, 1.5f, 3.5f };
            List<GameEntity> bats = new List<GameEntity>();

            foreach (float x in columns)
                bats.Add(scene.SpawnBat(new float3(x, MobTestScene.GROUND + HIGH_SURFACE_ABOVE_GROUND, CENTER), 0f));

            float lowHeight = player.position.Value.y + LOW_ABOVE_ENEMY;
            Dictionary<GameEntity, float3> lowPoints = new Dictionary<GameEntity, float3>();

            for (int tick = 0; tick < DESCENT_TICKS; tick++)
            {
                scene.RunTicks(1);

                foreach (GameEntity bat in bats)
                {
                    if (lowPoints.ContainsKey(bat) == false && bat.position.Value.y <= lowHeight)
                        lowPoints.Add(bat, bat.position.Value);
                }
            }

            Assert.That(lowPoints.Count, Is.EqualTo(bats.Count), "За 10 с к врагу спустились не все мыши, а " + lowPoints.Count);
            List<float3> points = new List<float3>(lowPoints.Values);

            for (int first = 0; first < points.Count; first++)
            {
                for (int second = first + 1; second < points.Count; second++)
                {
                    float apart = math.distance(points[first].xz, points[second].xz);
                    Assert.That(apart, Is.GreaterThan(0.5f), "Две мыши спустились в одной колонке");
                }
            }
        }

        /// <remarks>
        /// Вертикальный ход пути стоит над XZ старта, личная дистанция сдвигает тело на сантиметры,
        /// и нормированный остаток разворачивал бы корпус каждый тик.
        /// </remarks>
        [Test]
        public void SeveralBatsAboveOneEnemy_DescendWithoutSpinning()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.AddAirLayerAbove();
            GameEntity player = scene.SpawnPlayer(new float3(CENTER, MobTestScene.GROUND, 3.5f));
            float[] columns = { -2.5f, -0.5f, 1.5f, 3.5f };
            List<GameEntity> bats = new List<GameEntity>();

            foreach (float x in columns)
                bats.Add(scene.SpawnBat(new float3(x, MobTestScene.GROUND + HIGH_SURFACE_ABOVE_GROUND, CENTER), 0f));

            float lowHeight = player.position.Value.y + LOW_ABOVE_ENEMY;
            DescentTurnMeter meter = new DescentTurnMeter(bats);

            for (int tick = 0; tick < DESCENT_TICKS; tick++)
            {
                scene.RunTicks(1);
                meter.Measure(lowHeight);
            }

            // Спускаясь наискось, мышь один раз доворачивает к своей точке; крутиться — это поворачивать туда-обратно.
            foreach (GameEntity bat in bats)
            {
                Assert.That(meter.SwungDegreesOf(bat), Is.LessThanOrEqualTo(MAX_DESCENT_TURN_DEGREES), "Мышь #" + bat.networkId.Value + " крутилась на спуске; " + meter.Report());
                Assert.That(math.abs(meter.NetDegreesOf(bat)), Is.LessThanOrEqualTo(MAX_ALIGNMENT_TURN_DEGREES), "Мышь #" + bat.networkId.Value + " развернулась на спуске; " + meter.Report());
            }
        }

        /// <remarks>Две ожидающие рядом: личная дистанция разводит их, пока вертикаль пути стоит над местом старта.</remarks>
        [Test]
        public void WaitersAtTheWaitDistanceButTooHigh_DescendWithoutSpinning()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.AddAirLayerAbove();
            float3 enemyFeet = new float3(CENTER, MobTestScene.GROUND, CENTER);
            GameEntity player = scene.SpawnPlayer(enemyFeet);
            float waitDistance = WAIT_DISTANCE + WAIT_DISTANCE_SLACK;
            float sideways = WAITERS_APART / 2f;
            float behind = math.sqrt(waitDistance * waitDistance - sideways * sideways);
            float height = MobTestScene.GROUND + HIGH_SURFACE_ABOVE_GROUND;
            float3 leftFeet = enemyFeet + new float3(-sideways, 0f, -behind);
            float3 rightFeet = enemyFeet + new float3(sideways, 0f, -behind);
            leftFeet.y = height;
            rightFeet.y = height;
            List<GameEntity> bats = new List<GameEntity>
            {
                scene.SpawnBat(leftFeet, math.atan2(sideways, behind)),
                scene.SpawnBat(rightFeet, math.atan2(-sideways, behind))
            };
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            float waitHeight = player.position.Value.y + activity.FlyingWaitHeight;
            DescentTurnMeter meter = new DescentTurnMeter(bats);

            foreach (GameEntity bat in bats)
            {
                bat.RemoveMobBehaviourState();
                bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            }

            for (int tick = 0; tick < DESCENT_TICKS; tick++)
            {
                foreach (GameEntity bat in bats)
                    DecideToWait(activity, bat, player);

                scene.RunTicks(1);
                meter.Measure(waitHeight + DESCENT_END_MARGIN);
            }

            foreach (GameEntity bat in bats)
            {
                Assert.That(bat.position.Value.y, Is.LessThanOrEqualTo(waitHeight + DESCENT_END_MARGIN), "Ожидающая мышь не спустилась к высоте ожидания");
                Assert.That(meter.TurnedDegreesOf(bat), Is.LessThanOrEqualTo(MAX_DESCENT_TURN_DEGREES), "Ожидающая мышь крутилась на спуске; " + meter.Report());
            }
        }

        /// <remarks>
        /// Цель сдвинулась по высоте ближе <c>RepathDistance</c>: путь кончился, а новый придёт только через период
        /// поиска. Над своей точкой летун не должен рулить к остатку в сантиметры — он менял бы курс до нового пути.
        /// </remarks>
        [Test]
        public void FlyerOverItsFinalPoint_ChangesHeightWithoutTurning()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.AddAirLayerAbove();
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND, CENTER), 0f);
            bat.RemoveMobBehaviourState();
            GameEntity player = scene.SpawnPlayer(new float3(CENTER, MobTestScene.GROUND, CENTER + FAR_ENEMY_DISTANCE));
            bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            float3 finalPoint = bat.position.Value + new float3(FINAL_POINT_OFFSET, 0f, 0f);
            bat.AddMobMoveGoal(finalPoint, 1f, ARRIVAL_STOP_DISTANCE, false);
            scene.RunTicks(ARRIVAL_TICKS);
            Assert.That(bat.isMobArrived, Is.True, "Мышь сначала доходит до своей точки");

            // Новая точка выше и чуть в стороне; путь будто только что запрошен — следующий придёт через период.
            float3 raisedPoint = finalPoint + new float3(0f, HEIGHT_CHANGE, -FINAL_POINT_OFFSET);
            bat.ReplaceMobMoveGoal(raisedPoint, 1f, RAISED_STOP_DISTANCE, false);
            MobSteeringComponent steering = bat.mobSteering;
            bat.ReplaceMobSteering(steering.SpeedShare, steering.WaypointIndex, steering.PathFoundAtTick, scene.Tick, steering.ProgressPosition, steering.ProgressTick);
            float previousYaw = MovementStep.YawOf(bat.rotation.Value);
            float turnedDegrees = 0f;
            float levelTolerance = FlightNavigationSettings.Default.LevelTolerance;

            for (int tick = 0; tick < HEIGHT_CHANGE_TICKS && math.abs(raisedPoint.y - bat.position.Value.y) > levelTolerance; tick++)
            {
                scene.RunTicks(1);
                float yaw = MovementStep.YawOf(bat.rotation.Value);
                turnedDegrees += math.degrees(math.abs(math.atan2(math.sin(yaw - previousYaw), math.cos(yaw - previousYaw))));
                previousYaw = yaw;
            }

            Assert.That(bat.position.Value.y, Is.EqualTo(raisedPoint.y).Within(levelTolerance), "Мышь поднялась к новой высоте точки");
            Assert.That(turnedDegrees, Is.LessThanOrEqualTo(MAX_DESCENT_TURN_DEGREES), "Над своей точкой мышь меняла курс");
        }

        /// <summary>Решение ожидания так, как его применяет система решений, но каждый тик.</summary>
        private static void DecideToWait(WaitForAttackActivityData activity, GameEntity bat, GameEntity player)
        {
            MobSituation situation = new MobSituation
            {
                HasTarget = true,
                SeesTarget = true,
                TargetPosition = player.position.Value,
                Position = bat.position.Value,
                AttackWaitDistance = WAIT_DISTANCE,
                IsFlying = true
            };
            MobDecision decision = new MobDecision();
            activity.Act(situation, ref decision);

            if (decision.Move == MobMoveOrder.GoTo)
                bat.ReplaceMobMoveGoal(decision.Goal, decision.SpeedShare, decision.StopDistance, false);
            else if (decision.Move == MobMoveOrder.Stop && bat.hasMobMoveGoal)
                bat.RemoveMobMoveGoal();

            if (decision.HasLookGoal)
                bat.ReplaceMobLookGoal(decision.LookGoal, decision.LooksWhileMoving);
            else if (bat.hasMobLookGoal)
                bat.RemoveMobLookGoal();
        }

        private static MobSituation WaitingSituation(float3 position, bool isFlying)
        {
            return new MobSituation
            {
                HasTarget = true,
                SeesTarget = true,
                TargetPosition = float3.zero,
                Position = position,
                AttackWaitDistance = WAIT_DISTANCE,
                IsFlying = isFlying
            };
        }

        private sealed class DescentTurnMeter
        {
            private const float MIN_DESCENT_METRES_PER_TICK = 0.005f;

            private readonly List<GameEntity> _bats;
            private readonly Dictionary<GameEntity, float> _turnedDegrees = new Dictionary<GameEntity, float>();
            private readonly Dictionary<GameEntity, float> _netDegrees = new Dictionary<GameEntity, float>();
            private readonly Dictionary<GameEntity, float> _previousYaws = new Dictionary<GameEntity, float>();
            private readonly Dictionary<GameEntity, float> _previousHeights = new Dictionary<GameEntity, float>();
            private readonly Dictionary<GameEntity, int> _descentTicks = new Dictionary<GameEntity, int>();

            public DescentTurnMeter(List<GameEntity> bats)
            {
                _bats = bats;

                foreach (GameEntity bat in bats)
                {
                    _turnedDegrees[bat] = 0f;
                    _netDegrees[bat] = 0f;
                    _descentTicks[bat] = 0;
                    Remember(bat);
                }
            }

            public void Measure(float lowHeight)
            {
                foreach (GameEntity bat in _bats)
                {
                    float height = bat.position.Value.y;
                    bool isDescending = _previousHeights[bat] - height > MIN_DESCENT_METRES_PER_TICK;
                    bool wasAboveLowHeight = _previousHeights[bat] > lowHeight;

                    if (isDescending && wasAboveLowHeight)
                    {
                        float turn = WrappedAngle(MovementStep.YawOf(bat.rotation.Value) - _previousYaws[bat]);
                        _turnedDegrees[bat] += math.degrees(math.abs(turn));
                        _netDegrees[bat] += math.degrees(turn);
                        _descentTicks[bat]++;
                    }

                    Remember(bat);
                }
            }

            public float TurnedDegreesOf(GameEntity bat)
            {
                return _turnedDegrees[bat];
            }

            /// <summary>Поворот на спуске с учётом знака: один доворот к точке даёт столько же, сколько весь поворот.</summary>
            public float NetDegreesOf(GameEntity bat)
            {
                return _netDegrees[bat];
            }

            /// <summary>Сколько поворота ушло на повороты туда-обратно сверх итогового.</summary>
            public float SwungDegreesOf(GameEntity bat)
            {
                return _turnedDegrees[bat] - math.abs(_netDegrees[bat]);
            }

            public string Report()
            {
                List<string> parts = new List<string>();

                foreach (GameEntity bat in _bats)
                    parts.Add("#" + bat.networkId.Value + ": " + _turnedDegrees[bat].ToString("F1") + "° (итог " + _netDegrees[bat].ToString("F1") + "°) за " + _descentTicks[bat] + " тиков спуска");

                return string.Join(", ", parts);
            }

            private void Remember(GameEntity bat)
            {
                _previousYaws[bat] = MovementStep.YawOf(bat.rotation.Value);
                _previousHeights[bat] = bat.position.Value.y;
            }

            private static float WrappedAngle(float angle)
            {
                return math.atan2(math.sin(angle), math.cos(angle));
            }
        }
    }
}

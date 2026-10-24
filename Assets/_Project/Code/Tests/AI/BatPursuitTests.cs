using System.Collections.Generic;
using _Project.Code.Shared.AI;
using _Project.Code.Shared.AI.Activities;
using _Project.Code.Shared.Gameplay.Features.MobSteering;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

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
        private readonly FlightNavigationSettingsFactory _flightNavigationSettingsFactory;
        private readonly MovementStep _movementStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BatPursuitTests()
        {
            _flightNavigationSettingsFactory = _testComposition.Get<FlightNavigationSettingsFactory>();
            _movementStep = _testComposition.Get<MovementStep>();
        }

        [Test]
        public void FlyingWaiter_AimsAtTheWaitHeightAboveTheEnemyNotItsOwnHeight()
        {
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            MobSituation situation = WaitingSituation(new float3(0f, HIGH_ABOVE_ENEMY, -WAIT_DISTANCE - 2f), isFlying: true);
            MobDecision decision = new MobDecision();

            activity.Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo));
            Assert.That(decision.Goal.y, Is.EqualTo(situation.TargetPosition.y + activity.FlyingWaitHeight), "Waiting height is relative to the enemy, not the bat");
        }

        [Test]
        public void FlyingWaiter_AtTheWaitDistanceButTooHigh_KeepsMovingDown()
        {
            WaitForAttackActivityData activity = new WaitForAttackActivityData();
            MobSituation situation = WaitingSituation(new float3(0f, HIGH_ABOVE_ENEMY, -WAIT_DISTANCE), isFlying: true);
            MobDecision decision = new MobDecision();

            activity.Act(situation, ref decision);

            Assert.That(decision.Move, Is.EqualTo(MobMoveOrder.GoTo), "A flyer at the right distance but too high keeps moving");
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
            Assert.That(decision.Goal.y, Is.EqualTo(situation.Position.y), "Ground height comes from terrain under the path");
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
            Assert.That(math.distance(decision.Goal, expected), Is.LessThan(0.001f), "The approach point is on the bat side");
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

            Assert.That(bat.position.Value.y, Is.LessThan(MobTestScene.GROUND + HIGH_ABOVE_ENEMY), "A point at the current height must not raise the bat by 0.5 m per path");
            Assert.That(bat.position.Value.y, Is.EqualTo(MobTestScene.GROUND + 1.5f).Within(_flightNavigationSettingsFactory.Create().LevelTolerance), "The goal is away from the enemy: no body height offset");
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
            float allowedTop = waitHeight + 0.5f + _flightNavigationSettingsFactory.Create().LevelTolerance;
            Assert.That(highest, Is.LessThanOrEqualTo(startHeight + _flightNavigationSettingsFactory.Create().LevelTolerance), "A waiting bat must not gain height with each path");

            foreach (GameEntity bat in bats)
            {
                string state = scene.StateNameOf(bat);
                Assert.That(bat.position.Value.y, Is.LessThanOrEqualTo(allowedTop), "Bat in state " + state + " stayed above the enemy");
                Assert.That(bat.position.Value.y, Is.GreaterThan(player.position.Value.y), "The bat does not land");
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
                bool isShifted = tick / TARGET_SHIFT_TICKS % 2 == 1;
                float3 feet = enemyFeet + new float3(0f, 0f, isShifted ? TARGET_SHIFT : -TARGET_SHIFT);
                player.ReplacePosition(feet);
                bat.ReplaceMobTarget(player.networkId.Value, feet, scene.Tick, false);
                bat.ReplaceMobMoveGoal(feet, 1f, 1.2f, false);
                scene.RunTicks(1);
                farthest = math.max(farthest, bat.position.Value.x);
            }

            Assert.That(farthest, Is.GreaterThan(LEDGE_START_X + 2f), "The bat never cleared the ledge edge");
            Assert.That(bat.position.Value.y, Is.GreaterThan(MobTestScene.GROUND + LEDGE_HEIGHT), "Above the ledge, the bat stays above its top");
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

            Assert.That(lowPoints.Count, Is.EqualTo(bats.Count), "Not all bats descended to the enemy in 10 s; count: " + lowPoints.Count);
            List<float3> points = new List<float3>(lowPoints.Values);

            for (int first = 0; first < points.Count; first++)
            {
                for (int second = first + 1; second < points.Count; second++)
                {
                    float apart = math.distance(points[first].xz, points[second].xz);
                    Assert.That(apart, Is.GreaterThan(0.5f), "Two bats descended in the same column");
                }
            }
        }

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

            foreach (GameEntity bat in bats)
            {
                Assert.That(meter.ExcessTurnDegreesOf(bat), Is.LessThanOrEqualTo(MAX_DESCENT_TURN_DEGREES), "Bat #" + bat.networkId.Value + " spun during descent; " + meter.Report()
                );
                Assert.That(math.abs(meter.NetDegreesOf(bat)), Is.LessThanOrEqualTo(MAX_ALIGNMENT_TURN_DEGREES), "Bat #" + bat.networkId.Value + " turned during descent; " + meter.Report()
                );
            }
        }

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
                Assert.That(bat.position.Value.y, Is.LessThanOrEqualTo(waitHeight + DESCENT_END_MARGIN), "The waiting bat did not descend to its waiting height");
                Assert.That(meter.TurnedDegreesOf(bat), Is.LessThanOrEqualTo(MAX_DESCENT_TURN_DEGREES), "The waiting bat spun during descent; " + meter.Report());
            }
        }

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
            Assert.That(bat.isMobArrived, Is.True, "The bat first reaches its goal");

            float3 raisedPoint = finalPoint + new float3(0f, HEIGHT_CHANGE, -FINAL_POINT_OFFSET);
            bat.ReplaceMobMoveGoal(raisedPoint, 1f, RAISED_STOP_DISTANCE, false);
            MobSteeringComponent steering = bat.mobSteering;
            bat.ReplaceMobSteering(steering.SpeedShare, steering.WaypointIndex, steering.PathFoundAtTick, scene.Tick, steering.ProgressPosition, steering.ProgressTick);
            float previousYaw = _movementStep.YawOf(bat.rotation.Value);
            float turnedDegrees = 0f;
            float levelTolerance = _flightNavigationSettingsFactory.Create().LevelTolerance;

            for (int tick = 0; tick < HEIGHT_CHANGE_TICKS && math.abs(raisedPoint.y - bat.position.Value.y) > levelTolerance; tick++)
            {
                scene.RunTicks(1);
                float yaw = _movementStep.YawOf(bat.rotation.Value);
                turnedDegrees += math.degrees(math.abs(math.atan2(math.sin(yaw - previousYaw), math.cos(yaw - previousYaw))));
                previousYaw = yaw;
            }

            Assert.That(bat.position.Value.y, Is.EqualTo(raisedPoint.y).Within(levelTolerance), "The bat climbed to the new goal height");
            Assert.That(turnedDegrees, Is.LessThanOrEqualTo(MAX_DESCENT_TURN_DEGREES), "The bat changed heading above its goal");
        }

        private void DecideToWait(WaitForAttackActivityData activity, GameEntity bat, GameEntity player)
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

        private MobSituation WaitingSituation(float3 position, bool isFlying)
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
            private readonly MovementStep _movementStep;
            private readonly AuthoringComposition _testComposition = new AuthoringComposition();
            public DescentTurnMeter(List<GameEntity> bats)
            {
                _movementStep = _testComposition.Get<MovementStep>();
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
                        float turn = WrappedAngle(_movementStep.YawOf(bat.rotation.Value) - _previousYaws[bat]);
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

            public float NetDegreesOf(GameEntity bat)
            {
                return _netDegrees[bat];
            }

            public float ExcessTurnDegreesOf(GameEntity bat)
            {
                return _turnedDegrees[bat] - math.abs(_netDegrees[bat]);
            }

            public string Report()
            {
                List<string> parts = new List<string>();

                foreach (GameEntity bat in _bats)
                    parts.Add("#" + bat.networkId.Value + ": " + _turnedDegrees[bat].ToString("F1") + "° (net " + _netDegrees[bat].ToString("F1") + "°) over " + _descentTicks[bat] + " descent ticks"
                    );
                return string.Join(", ", parts);
            }

            private void Remember(GameEntity bat)
            {
                _previousYaws[bat] = _movementStep.YawOf(bat.rotation.Value);
                _previousHeights[bat] = bat.position.Value.y;
            }

            private float WrappedAngle(float angle)
            {
                return math.atan2(math.sin(angle), math.cos(angle));
            }
        }
    }
}

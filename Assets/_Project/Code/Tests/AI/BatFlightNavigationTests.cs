using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Navigation;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class BatFlightNavigationTests
    {
        private const int SEED = 1847;
        private const float STOP_DISTANCE = 0.5f;
        private const int TRAVEL_TICKS = 600;
        private const float MAX_TICK_DISTANCE = 0.2f;
        private const float TARGET_BODY_MARGIN = 0.05f;
        private const float HIGH_ABOVE_GROUND = 9f;
        private const float FAR_GOAL_X = 24.5f;
        private const float MOVING_SPEED = 2f;
        private const float CHANGING_HEIGHT_SPEED = 0.5f;
        private const int MIN_DESCENT_ON_THE_MOVE_TICKS = 30;
        private readonly FlightNavigationSettingsFactory _flightNavigationSettingsFactory;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BatFlightNavigationTests()
        {
            _flightNavigationSettingsFactory = _testComposition.Get<FlightNavigationSettingsFactory>();
        }

        [Test]
        public void GroundEnemy_BatAdjustsHeightAndStopsNearItsBody()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            GameEntity player = scene.SpawnPlayer(new float3(4.5f, MobTestScene.GROUND, 0.5f));
            float stopDistance = TargetStopDistance(bat, player);
            bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            bat.AddMobMoveGoal(player.position.Value, 1f, stopDistance, false);

            RunSafe(scene, bat, TRAVEL_TICKS, out _);

            Assert.That(bat.isMobArrived, Is.True);
            Assert.That(math.distance(bat.position.Value.xz, player.position.Value.xz), Is.LessThanOrEqualTo(stopDistance + 0.1f));
            float wantedHeight = player.position.Value.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset;
            Assert.That(bat.position.Value.y, Is.EqualTo(wantedHeight).Within(_flightNavigationSettingsFactory.Create().LevelTolerance));
            Assert.That(bat.isGrounded, Is.False);
        }

        [Test]
        public void SurfaceHill_BatRisesBeforeCrossingTheLedge()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.PlaceBlocksInBox(new int3(4, MobTestScene.GROUND, -4), new int3(8, MobTestScene.GROUND + 3, 4), BlockType.Stone);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            float3 goal = new float3(12.5f, MobTestScene.GROUND, 0.5f);
            bat.AddMobMoveGoal(goal, 1f, STOP_DISTANCE, false);

            RunSafe(scene, bat, TRAVEL_TICKS, out float highest);

            Assert.That(highest, Is.GreaterThan(MobTestScene.GROUND + 4f));
            Assert.That(math.distance(bat.position.Value.xz, goal.xz), Is.LessThanOrEqualTo(STOP_DISTANCE + 0.1f));
            Assert.That(bat.isMobArrived, Is.True);
        }

        [Test]
        public void OpenAir_BatDescendsWhileFlyingForward()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.AddAirLayerAbove();
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND + HIGH_ABOVE_GROUND, 0.5f));
            float3 goal = new float3(FAR_GOAL_X, MobTestScene.GROUND, 0.5f);
            bat.AddMobMoveGoal(goal, 1f, STOP_DISTANCE, false);
            int descentOnTheMoveTicks = 0;

            for (int tick = 0; tick < TRAVEL_TICKS && bat.isMobArrived == false; tick++)
            {
                RunSafe(scene, bat, 1, out _);
                float3 velocity = bat.velocity.Value;
                bool isMovingForward = math.length(velocity.xz) > MOVING_SPEED;
                bool isDescending = velocity.y < -CHANGING_HEIGHT_SPEED;

                if (isMovingForward && isDescending)
                    descentOnTheMoveTicks++;
            }

            Assert.That(bat.isMobArrived, Is.True);
            Assert.That(descentOnTheMoveTicks, Is.GreaterThanOrEqualTo(MIN_DESCENT_ON_THE_MOVE_TICKS), "The bat changes height while moving, not directly above the target");
        }

        [Test]
        public void SurfaceRoof_BatFliesUnderItUsingTheDefaultBudget()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.PlaceBlocksInBox(new int3(-3, MobTestScene.GROUND + 3, -4), new int3(16, MobTestScene.GROUND + 3, 4), BlockType.Stone);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            float3 goal = new float3(12.5f, MobTestScene.GROUND, 0.5f);
            bat.AddMobMoveGoal(goal, 1f, STOP_DISTANCE, false);

            RunSafe(scene, bat, TRAVEL_TICKS, out float highest);

            Assert.That(bat.isMobArrived, Is.True);
            Assert.That(math.distance(bat.position.Value.xz, goal.xz), Is.LessThanOrEqualTo(STOP_DISTANCE + 0.1f));
            Assert.That(highest, Is.EqualTo(bat.flight.TargetHeight).Within(0.01f));
            Assert.That(highest, Is.LessThan(MobTestScene.GROUND + 2f), "Steering must not climb through the overhang");
            Assert.That(bat.path.VisitedNodes, Is.LessThanOrEqualTo(1000));
        }

        [Test]
        public void SurfaceRoofWithAWall_BatFliesTheSideDetourWithTheDefaultBudget()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.PlaceBlocksInBox(new int3(-3, MobTestScene.GROUND + 5, -6), new int3(18, MobTestScene.GROUND + 5, 6), BlockType.Stone);
            scene.World.PlaceBlocksInBox(new int3(4, MobTestScene.GROUND, -2), new int3(4, MobTestScene.GROUND + 2, 2), BlockType.Stone);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            float3 goal = new float3(14.5f, MobTestScene.GROUND, 0.5f);
            bat.AddMobMoveGoal(goal, 1f, STOP_DISTANCE, false);

            RunSafe(scene, bat, TRAVEL_TICKS, out float highest);

            Assert.That(bat.isMobArrived, Is.True);
            Assert.That(math.distance(bat.position.Value.xz, goal.xz), Is.LessThanOrEqualTo(STOP_DISTANCE + 0.1f));
            Assert.That(highest, Is.LessThan(MobTestScene.GROUND + 2f));
            Assert.That(bat.path.VisitedNodes, Is.LessThanOrEqualTo(1000));
        }

        [Test]
        public void EnemyStraightAbove_BatClimbsThroughSeveralLocalVolumes()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.AddAirLayerAbove();
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            GameEntity player = scene.SpawnPlayer(bat.position.Value + new float3(0f, 15f, 0f));
            bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            bat.AddMobMoveGoal(player.position.Value, 1f, TargetStopDistance(bat, player), false);

            RunSafe(scene, bat, TRAVEL_TICKS, out _);

            Assert.That(bat.position.Value.y, Is.EqualTo(player.position.Value.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset).Within(0.25f));
            Assert.That(bat.isMobArrived, Is.True, "Matching XZ must not end pursuit before climbing");
            Assert.That(bat.hasMobIgnoredTarget, Is.False);
        }

        [Test]
        public void VerticalReturnHome_ContinuesItsPartialDescentWithoutAnEnemyTarget()
        {
            using MobTestScene scene = new MobTestScene(SEED).WithPathSearchLimit(22);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND + 14f, 0.5f));
            float3 home = new float3(0.5f, MobTestScene.GROUND + 1.5f, 0.5f);
            bat.ReplaceMobHome(home);
            bat.AddMobMoveGoal(home, 1f, STOP_DISTANCE, false);
            bool hasReachedPartialEnd = false;
            uint firstPartialTick = 0;

            for (int tick = 0; tick < TRAVEL_TICKS; tick++)
            {
                RunSafe(scene, bat, 1, out _);
                Assert.That(bat.hasMobTarget, Is.False);
                bool hasPartialPath = bat.hasPath && bat.path.Failure == PathFailure.NodeLimit && bat.path.Waypoints.Length > 0;

                if (hasPartialPath == false)
                    continue;

                if (firstPartialTick == 0)
                    firstPartialTick = bat.path.FoundAtTick;

                float partialHeight = bat.path.Waypoints[bat.path.Waypoints.Length - 1].Feet.y;
                bool isAtPartialEnd = math.abs(bat.position.Value.y - partialHeight) <= _flightNavigationSettingsFactory.Create().LevelTolerance;

                if (isAtPartialEnd)
                {
                    hasReachedPartialEnd = true;
                    Assert.That(bat.isMobArrived, Is.False, "Home XZ matches, but a partial descent does not complete the return");
                }
            }

            Assert.That(hasReachedPartialEnd, Is.True, "The reduced budget must split the vertical route");
            Assert.That(bat.path.ReachesGoal, Is.True);
            Assert.That(bat.path.FoundAtTick, Is.GreaterThan(firstPartialTick));
            Assert.That(bat.isMobArrived, Is.True);
            Assert.That(bat.position.Value.y, Is.EqualTo(home.y).Within(_flightNavigationSettingsFactory.Create().LevelTolerance));
        }

        [Test]
        public void MovingEnemy_ChangesFlightHeightAfterANewPath()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            GameEntity player = scene.SpawnPlayer(new float3(4.5f, MobTestScene.GROUND, 0.5f));
            float stopDistance = TargetStopDistance(bat, player);
            bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            bat.AddMobMoveGoal(player.position.Value, 1f, stopDistance, false);
            RunSafe(scene, bat, 180, out _);
            float before = bat.position.Value.y;
            player.ReplacePosition(player.position.Value + new float3(0f, 4f, 0f));

            bat.ReplaceMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            bat.ReplaceMobMoveGoal(player.position.Value, 1f, stopDistance, false);

            RunSafe(scene, bat, 180, out _);

            Assert.That(bat.position.Value.y, Is.GreaterThan(before + 3f));
            Assert.That(bat.position.Value.y, Is.EqualTo(player.position.Value.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset).Within(0.25f));
        }

        [Test]
        public void LocalAirWall_DefaultBudgetFindsADetourAndTheBatFliesIt()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            scene.World.PlaceBlocksInBox(new int3(2, MobTestScene.GROUND, -2), new int3(2, MobTestScene.GROUND + 3, 2), BlockType.Stone);
            GameEntity bat = CreateDrivenBat(scene, new float3(0.5f, MobTestScene.GROUND, 0.5f));
            GameEntity player = scene.SpawnPlayer(new float3(4.5f, MobTestScene.GROUND + 1f, 0.5f));
            float stopDistance = TargetStopDistance(bat, player);
            bat.AddMobTarget(player.networkId.Value, player.position.Value, scene.Tick, false);
            bat.AddMobMoveGoal(player.position.Value, 1f, stopDistance, false);

            RunSafe(scene, bat, TRAVEL_TICKS, out _);

            Assert.That(bat.isMobArrived, Is.True);
            Assert.That(bat.hasMobIgnoredTarget, Is.False, "The local search limit does not make a visible target unreachable");
            Assert.That(math.distance(bat.position.Value.xz, player.position.Value.xz), Is.LessThanOrEqualTo(stopDistance + 0.1f));
            Assert.That(bat.position.Value.y, Is.EqualTo(player.position.Value.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset).Within(0.25f));
        }

        private GameEntity CreateDrivenBat(MobTestScene scene, float3 surfaceFeet)
        {
            GameEntity bat = scene.SpawnBat(surfaceFeet, 0f);
            bat.RemoveMobBehaviourState();

            return bat;
        }

        private float TargetStopDistance(GameEntity bat, GameEntity target)
        {
            return bat.capsuleShape.Radius + target.capsuleShape.Radius + TARGET_BODY_MARGIN;
        }

        private void RunSafe(MobTestScene scene, GameEntity bat, int ticks, out float highest)
        {
            highest = bat.position.Value.y;

            for (int tick = 0; tick < ticks; tick++)
            {
                float3 before = bat.position.Value;
                scene.RunTicks(1);
                float3 after = bat.position.Value;
                highest = math.max(highest, after.y);
                float verticalLimit = bat.flight.VerticalSpeed * SimulationTime.TICK_DELTA + 0.001f;
                Assert.That(math.abs(after.y - before.y), Is.LessThanOrEqualTo(verticalLimit), "Height changes only through physical vertical steps, without teleporting to the path");
                float tickDistanceLimit = MAX_TICK_DISTANCE;
                GameEntity target = bat.hasMobTarget ? scene.World.Game.GetEntityWithNetworkId(bat.mobTarget.NetworkId) : null;

                bool canOverlapTarget = target != null && after.y < target.position.Value.y + target.capsuleShape.Height
                    && target.position.Value.y < after.y + bat.capsuleShape.Height;

                if (canOverlapTarget)
                    tickDistanceLimit += bat.capsuleShape.Radius + target.capsuleShape.Radius;

                Assert.That(math.distance(before.xz, after.xz), Is.LessThanOrEqualTo(tickDistanceLimit), "Horizontal displacement exceeds the physical step and allowed capsule correction");
                bool blocked = default(VoxelBox).IsBlocked(scene.World, after, bat.capsuleShape.Radius, bat.capsuleShape.Height, out _, out _);
                Assert.That(blocked, Is.False, "The full bat box hit a block");
                Assert.That(bat.isGrounded, Is.False, "Voluntary flight touches the ground");
            }
        }
    }
}

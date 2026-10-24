using NUnit.Framework;
using _Project.Code.Shared.Navigation;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.AI
{
    [TestFixture]
    public sealed class BatAirPathTests
    {
        private const int SEED = 1432;
        private const float CENTER = 0.5f;
        private const float SURFACE_ABOVE_GROUND = 8.5f;
        private const float TARGET_DISTANCE = 8f;
        private const float MIN_PROGRESS = 2f;
        private const int CHASE_TICKS = 300;
        private const int CONTINUE_TICKS = 300;
        private readonly FlightNavigationSettingsFactory _flightNavigationSettingsFactory;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public BatAirPathTests()
        {
            _flightNavigationSettingsFactory = _testComposition.Get<FlightNavigationSettingsFactory>();
        }

        [Test]
        public void HighBat_OpenAirResumesFlightTowardsVisibleEnemy()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + SURFACE_ABOVE_GROUND, CENTER), 0f);
            float3 start = bat.position.Value;
            GameEntity player = scene.SpawnPlayer(start + new float3(0f, 0f, TARGET_DISTANCE));

            scene.RunTicks(CHASE_TICKS);

            Assert.That(bat.isCanMove, Is.True, "Movement is allowed by the action and interruption state");
            Assert.That(bat.hasMobSight, Is.True, "The enemy is visible in open air");
            Assert.That(bat.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(math.distance(start.xz, bat.position.Value.xz), Is.GreaterThan(MIN_PROGRESS), "Ground path failure left the bat hovering with a visible target");
            float expectedHeight = player.position.Value.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset;
            Assert.That(bat.position.Value.y, Is.EqualTo(expectedHeight).Within(_flightNavigationSettingsFactory.Create().LevelTolerance), "Final approach reaches the live target height");
        }

        [Test]
        public void KnownEnemyChangesDirection_HighBatResumesFlight()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + SURFACE_ABOVE_GROUND, CENTER), 0f);
            float3 home = bat.position.Value;
            GameEntity player = scene.SpawnDurablePlayer(home + new float3(0f, 0f, TARGET_DISTANCE));
            scene.RunTicks(CHASE_TICKS);
            float3 beforeTurn = bat.position.Value;

            player.ReplacePosition(home + new float3(-TARGET_DISTANCE, 0f, 0f));
            scene.RunTicks(CHASE_TICKS);

            Assert.That(bat.hasMobSight, Is.True);
            Assert.That(bat.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(bat.path.ReachesGoal, Is.True);
            Assert.That(math.distance(beforeTurn.xz, bat.position.Value.xz), Is.GreaterThan(MIN_PROGRESS));
            Assert.That(bat.position.Value.x, Is.LessThan(beforeTurn.x));
            float expectedHeight = player.position.Value.y + _flightNavigationSettingsFactory.Create().GoalHeightOffset;
            Assert.That(bat.position.Value.y, Is.EqualTo(expectedHeight).Within(_flightNavigationSettingsFactory.Create().LevelTolerance));
        }

        [TestCase(100, 0.1f)]
        [TestCase(150, 0.3f)]
        [TestCase(200, 2f)]
        public void PartialFlightPath_ContinuesBeyondTheFirstCheckedSegment(int checkLimit, float firstSegmentLength)
        {
            using MobTestScene scene = new MobTestScene(SEED).WithPathSearchLimit(checkLimit);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + SURFACE_ABOVE_GROUND, CENTER), 0f);
            float3 start = bat.position.Value;
            GameEntity player = scene.SpawnPlayer(start + new float3(0f, 0f, TARGET_DISTANCE));

            scene.RunTicks(CONTINUE_TICKS);

            Assert.That(bat.hasMobSight, Is.True);
            Assert.That(bat.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(math.distance(start.xz, bat.position.Value.xz), Is.GreaterThan(firstSegmentLength), "An exhausted partial path must trigger another search");
            Assert.That(bat.hasMobIgnoredTarget, Is.False, "The check limit does not prove the visible enemy is unreachable");
        }
    }
}

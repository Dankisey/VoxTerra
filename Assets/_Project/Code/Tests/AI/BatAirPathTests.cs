using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.AI
{
    /// <summary>Открытый воздушный ход не требует опоры в восьми блоках под летящим телом.</summary>
    [TestFixture]
    public sealed class BatAirPathTests
    {
        private const int SEED = 1432;
        private const float CENTER = 0.5f;
        private const float SURFACE_ABOVE_GROUND = 8.5f;
        private const float TARGET_DISTANCE = 8f;
        private const float MIN_PROGRESS = 2f;
        private const int CHASE_TICKS = 90;
        private const int CONTINUE_TICKS = 150;

        [Test]
        public void HighBat_OpenAirResumesFlightTowardsVisibleEnemy()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + SURFACE_ABOVE_GROUND, CENTER), 0f);
            float3 start = bat.position.Value;
            GameEntity player = scene.SpawnPlayer(start + new float3(0f, 0f, TARGET_DISTANCE));

            scene.RunTicks(CHASE_TICKS);

            Assert.That(bat.isCanMove, Is.True, "Движение не запрещено действием или прерыванием");
            Assert.That(bat.hasMobSight, Is.True, "В открытом воздухе враг действительно виден");
            Assert.That(bat.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(math.distance(start.xz, bat.position.Value.xz), Is.GreaterThan(MIN_PROGRESS), "Наземный отказ оставил мышь висеть с видимой целью");
            Assert.That(bat.position.Value.y, Is.EqualTo(start.y).Within(0.001f), "Этот ход сохраняет текущую высоту полёта");
        }

        [Test]
        public void KnownEnemyChangesDirection_HighBatResumesFlight()
        {
            using MobTestScene scene = new MobTestScene(SEED);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + SURFACE_ABOVE_GROUND, CENTER), 0f);
            float3 home = bat.position.Value;
            GameEntity player = scene.SpawnPlayer(home + new float3(0f, 0f, TARGET_DISTANCE));
            scene.RunTicks(CHASE_TICKS);
            float3 beforeTurn = bat.position.Value;

            player.ReplacePosition(home + new float3(-TARGET_DISTANCE, 0f, 0f));
            scene.RunTicks(CHASE_TICKS);

            Assert.That(bat.hasMobSight, Is.True);
            Assert.That(bat.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(bat.path.ReachesGoal, Is.True);
            Assert.That(math.distance(beforeTurn.xz, bat.position.Value.xz), Is.GreaterThan(MIN_PROGRESS));
            Assert.That(bat.position.Value.x, Is.LessThan(beforeTurn.x));
            Assert.That(bat.position.Value.y, Is.EqualTo(home.y).Within(0.001f));
        }

        [TestCase(1, 0.1f)]
        [TestCase(3, 0.3f)]
        [TestCase(20, 2f)]
        public void PartialFlightPath_ContinuesBeyondTheFirstCheckedSegment(int checkLimit, float firstSegmentLength)
        {
            using MobTestScene scene = new MobTestScene(SEED).WithPathSearchLimit(checkLimit);
            GameEntity bat = scene.SpawnBat(new float3(CENTER, MobTestScene.GROUND + SURFACE_ABOVE_GROUND, CENTER), 0f);
            float3 start = bat.position.Value;
            GameEntity player = scene.SpawnPlayer(start + new float3(0f, 0f, TARGET_DISTANCE));

            scene.RunTicks(CONTINUE_TICKS);

            Assert.That(bat.hasMobSight, Is.True);
            Assert.That(bat.mobTarget.NetworkId, Is.EqualTo(player.networkId.Value));
            Assert.That(math.distance(start.xz, bat.position.Value.xz), Is.GreaterThan(firstSegmentLength), "Исчерпанный частичный ход должен вызывать следующий поиск");
            Assert.That(bat.hasMobIgnoredTarget, Is.False, "Предел проверок не доказывает недостижимость видимого врага");
        }
    }
}

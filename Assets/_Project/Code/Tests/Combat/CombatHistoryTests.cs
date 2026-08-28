using _Project.Code.Shared.Combat;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatHistoryTests
    {
        [Test]
        public void HistoricalPose_RemainsAfterTargetMovesInLaterTick()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(10u);
            history.Record(Pose(2u, new float3(0f, 1f, 1f), false));
            history.BeginTick(11u);
            history.Record(Pose(2u, new float3(20f, 1f, 1f), false));

            bool found = history.TryGetPose(10u, 2u, out CombatHistoryPose pose);

            Assert.That(found, Is.True);
            Assert.That(pose.Position, Is.EqualTo(new float3(0f, 1f, 1f)));
        }

        [Test]
        public void HistoricalPose_PreservesIFramesAtTheClaimedTick()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(10u);
            history.Record(Pose(2u, new float3(0f, 1f, 1f), true));
            history.BeginTick(11u);
            history.Record(Pose(2u, new float3(0f, 1f, 1f), false));

            bool found = history.TryGetPose(10u, 2u, out CombatHistoryPose pose);

            Assert.That(found, Is.True);
            Assert.That(pose.IsInvulnerable, Is.True);
        }

        [Test]
        public void ClaimValidation_RejectsFutureOldAndReplayedRequest()
        {
            CombatHistory history = new CombatHistory();

            Assert.That(history.TryAcceptAction(20u, 1u, 1u, 21u, 1), Is.False);
            Assert.That(history.LastRejectReason(1u), Is.EqualTo(CombatLagCompensationRejectReason.FutureTick));
            Assert.That(history.TryAcceptAction(20u, 2u, 1u, 4u, 1), Is.False);
            Assert.That(history.LastRejectReason(2u), Is.EqualTo(CombatLagCompensationRejectReason.TooOld));
            Assert.That(history.TryAcceptAction(20u, 3u, 1u, 20u, 3), Is.True);
            Assert.That(history.TryAcceptAction(20u, 3u, 2u, 20u, 3), Is.False);
            Assert.That(history.LastRejectReason(3u), Is.EqualTo(CombatLagCompensationRejectReason.ReplayedRequest));
        }

        [Test]
        public void HistoryWrap_ReplacesOnlyTheOverwrittenTick()
        {
            CombatHistory history = new CombatHistory();

            for (uint tick = 1u; tick <= 33u; tick++)
            {
                history.BeginTick(tick);
                history.Record(Pose(2u, new float3(tick, 0f, 0f), false));
            }

            Assert.That(history.TryGetPose(1u, 2u, out _), Is.False);
            Assert.That(history.TryGetPose(33u, 2u, out CombatHistoryPose newest), Is.True);
            Assert.That(newest.Position.x, Is.EqualTo(33f));
        }

        private static CombatHistoryPose Pose(uint networkId, float3 position, bool isInvulnerable)
        {
            return new CombatHistoryPose
            {
                NetworkId = networkId,
                Position = position,
                Rotation = quaternion.identity,
                Radius = 0.4f,
                Height = 1.6875f,
                IsAlive = true,
                IsInvulnerable = isInvulnerable
            };
        }
    }
}

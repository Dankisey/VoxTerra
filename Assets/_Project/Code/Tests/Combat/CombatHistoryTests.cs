using _Project.Code.Shared.Combat.Hitboxes;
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
        public void RewindWindow_AcceptsOnlyTicksFromThePastWithinTheLimit()
        {
            const uint SERVER_TICK = 20u;
            const uint OLDEST_REWINDABLE_TICK = SERVER_TICK - CombatHistory.MAX_REWIND_TICKS;

            CombatHistory history = new CombatHistory();

            Assert.That(history.CanRewindTo(SERVER_TICK, SERVER_TICK + 1u), Is.False);
            Assert.That(history.CanRewindTo(SERVER_TICK, SERVER_TICK), Is.True);
            Assert.That(history.CanRewindTo(SERVER_TICK, OLDEST_REWINDABLE_TICK), Is.True);
            Assert.That(history.CanRewindTo(SERVER_TICK, OLDEST_REWINDABLE_TICK - 1u), Is.False);
        }

        /// <remarks>Вторая запись той же сущности в тике — не повод ронять сервер: остаётся последняя.</remarks>
        [Test]
        public void Record_SameEntityTwiceInOneTick_KeepsTheLatestPose()
        {
            CombatHistory history = new CombatHistory();
            history.BeginTick(10u);
            history.Record(Pose(2u, new float3(0f, 1f, 1f), false));
            history.Record(Pose(2u, new float3(5f, 1f, 1f), false));

            bool found = history.TryGetPose(10u, 2u, out CombatHistoryPose pose);

            Assert.That(found, Is.True);
            Assert.That(pose.Position, Is.EqualTo(new float3(5f, 1f, 1f)));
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

        /// <remarks>Без забывания запись уничтоженной сущности жила бы до конца сервера: <c>NetworkId</c> не переиспользуются.</remarks>
        [Test]
        public void DestroyedEntity_IsForgottenByTheHistory()
        {
            const uint SERVER_TICK = 20u;
            const uint SOURCE_ID = 3u;
            const ushort REQUEST_ID = 5;

            Contexts contexts = new Contexts();
            CombatHistory history = new CombatHistory();
            CombatHistoryCleaner cleaner = new CombatHistoryCleaner(contexts, history);
            GameEntity source = contexts.game.CreateEntity();
            source.AddNetworkId(SOURCE_ID);
            cleaner.Initialize();
            history.TryAcceptAction(SERVER_TICK, SOURCE_ID, 1u, SERVER_TICK, REQUEST_ID);

            source.Destroy();
            bool isSameRequestAcceptedAgain = history.TryAcceptAction(SERVER_TICK, SOURCE_ID, 2u, SERVER_TICK, REQUEST_ID);

            Assert.That(isSameRequestAcceptedAgain, Is.True);
            cleaner.Dispose();
        }

        private static CombatHistoryPose Pose(uint networkId, float3 position, bool isInvulnerable)
        {
            return new CombatHistoryPose
            {
                NetworkId = networkId,
                Position = position,
                Rotation = quaternion.identity,
                Hitbox = BodyHitbox.Standing(0.4f, 1.6875f),
                IsAlive = true,
                IsInvulnerable = isInvulnerable
            };
        }
    }
}

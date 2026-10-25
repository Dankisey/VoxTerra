using _Project.Code.Server.Net.Session;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.Net.Session;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class JoinJudgeTests
    {
        private const string BUILD_VERSION = "0.9+abc1234";
        private const ulong SCHEMA_FINGERPRINT = 111UL;
        private const ulong CONTENT_HASH = 222UL;
        private const int MAX_PLAYERS = 2;
        private const string PROFILE_ID = "0123456789abcdef0123456789abcdef";
        private const string OTHER_PROFILE_ID = "fedcba9876543210fedcba9876543210";
        private const string NICKNAME = "Tester";

        private readonly JoinJudge _judge = new(new NicknameRules(), new ProfileIdRules());
        private readonly JoinRequirements _requirements = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, MAX_PLAYERS, isOpen: true);

        [Test]
        public void MatchingClient_IsAccepted()
        {
            JoinRejection rejection = _judge.Judge(MatchingRequest(), _requirements, new ConnectedPlayers(), isHostClient: false);

            Assert.That(rejection, Is.EqualTo(JoinRejection.None));
        }

        [Test]
        public void OtherBuildVersion_IsRejected()
        {
            JoinRequestMessage request = new("0.9+fff0000", SCHEMA_FINGERPRINT, CONTENT_HASH, PROFILE_ID, NICKNAME);

            Assert.That(_judge.Judge(request, _requirements, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.BuildVersion));
        }

        [Test]
        public void OtherReplicationSchema_IsRejected()
        {
            JoinRequestMessage request = new(BUILD_VERSION, SCHEMA_FINGERPRINT + 1UL, CONTENT_HASH, PROFILE_ID, NICKNAME);

            Assert.That(_judge.Judge(request, _requirements, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.ReplicationSchema));
        }

        [Test]
        public void OtherCombatContent_IsRejected()
        {
            JoinRequestMessage request = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH + 1UL, PROFILE_ID, NICKNAME);

            Assert.That(_judge.Judge(request, _requirements, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.CombatContent));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not-a-guid")]
        [TestCase("00000000000000000000000000000000")]
        public void BrokenProfileId_IsRejected(string profileId)
        {
            JoinRequestMessage request = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, profileId, NICKNAME);

            Assert.That(_judge.Judge(request, _requirements, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.InvalidProfile));
        }

        [Test]
        public void BrokenNickname_IsRejected()
        {
            JoinRequestMessage request = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, PROFILE_ID, "a b");

            Assert.That(_judge.Judge(request, _requirements, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.InvalidNickname));
        }

        [Test]
        public void ProfileAlreadyOnline_IsRejected()
        {
            ConnectedPlayers players = new();
            players.Add(new ConnectedPlayer(1, PROFILE_ID, NICKNAME));

            Assert.That(_judge.Judge(MatchingRequest(), _requirements, players, isHostClient: false), Is.EqualTo(JoinRejection.AlreadyConnected));
        }

        [Test]
        public void FullServer_RejectsANewProfile()
        {
            ConnectedPlayers players = new();
            players.Add(new ConnectedPlayer(1, OTHER_PROFILE_ID, NICKNAME));
            players.Add(new ConnectedPlayer(2, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", NICKNAME));

            Assert.That(_judge.Judge(MatchingRequest(), _requirements, players, isHostClient: false), Is.EqualTo(JoinRejection.ServerFull));
        }

        [Test]
        public void LeftPlayer_FreesTheirProfileAndPlace()
        {
            ConnectedPlayers players = new();
            players.Add(new ConnectedPlayer(1, PROFILE_ID, NICKNAME));
            players.Add(new ConnectedPlayer(2, OTHER_PROFILE_ID, NICKNAME));
            players.Remove(1);

            Assert.That(_judge.Judge(MatchingRequest(), _requirements, players, isHostClient: false), Is.EqualTo(JoinRejection.None));
        }

        [Test]
        public void ClosedSession_RejectsAnotherPlayer()
        {
            JoinRequirements closed = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, MAX_PLAYERS, isOpen: false);

            Assert.That(_judge.Judge(MatchingRequest(), closed, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.SessionNotOpen));
        }

        [Test]
        public void ClosedSession_AcceptsTheHostClient()
        {
            JoinRequirements closed = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, MAX_PLAYERS, isOpen: false);

            Assert.That(_judge.Judge(MatchingRequest(), closed, new ConnectedPlayers(), isHostClient: true), Is.EqualTo(JoinRejection.None));
        }

        [Test]
        public void ClosedSession_StillReportsAVersionMismatch()
        {
            JoinRequirements closed = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, MAX_PLAYERS, isOpen: false);
            JoinRequestMessage request = new("0.9+fff0000", SCHEMA_FINGERPRINT, CONTENT_HASH, PROFILE_ID, NICKNAME);

            Assert.That(_judge.Judge(request, closed, new ConnectedPlayers(), isHostClient: false), Is.EqualTo(JoinRejection.BuildVersion));
        }

        [Test]
        public void RaisedPlayerLimit_AcceptsANewProfile()
        {
            ServerSessionSettings settings = new();
            settings.Assign(seed: 0, MAX_PLAYERS, isOpen: true);
            ConnectedPlayers players = new();
            players.Add(new ConnectedPlayer(1, OTHER_PROFILE_ID, NICKNAME));
            players.Add(new ConnectedPlayer(2, "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", NICKNAME));
            settings.TryChangeMaxPlayers(MAX_PLAYERS + 1);
            JoinRequirements raised = new(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, settings.MaxPlayers, settings.IsOpen);

            Assert.That(_judge.Judge(MatchingRequest(), raised, players, isHostClient: false), Is.EqualTo(JoinRejection.None));
        }

        [TestCase(0)]
        [TestCase(SessionLimits.MAX_PLAYERS + 1)]
        public void PlayerLimitOutsideRange_IsNotApplied(int maxPlayers)
        {
            ServerSessionSettings settings = new();
            settings.Assign(seed: 0, MAX_PLAYERS, isOpen: true);

            Assert.That(settings.TryChangeMaxPlayers(maxPlayers), Is.False);
            Assert.That(settings.MaxPlayers, Is.EqualTo(MAX_PLAYERS));
        }

        private JoinRequestMessage MatchingRequest()
        {
            return new JoinRequestMessage(BUILD_VERSION, SCHEMA_FINGERPRINT, CONTENT_HASH, PROFILE_ID, NICKNAME);
        }
    }
}

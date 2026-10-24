using _Project.Code.Shared.Gameplay.Features.Health;
using NUnit.Framework;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class PlayerTeamPickerTests
    {
        private Contexts _contexts;
        private PlayerTeamPicker _teams;
        private readonly TeamRelation _teamRelation;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PlayerTeamPickerTests()
        {
            _teamRelation = _testComposition.Get<TeamRelation>();
        }

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _teams = new PlayerTeamPicker(_contexts);
        }

        [Test]
        public void EveryNewPlayer_GetsATeamOfItsOwn()
        {
            GameEntity first = CreatePlayer(_teams.FreeTeam());
            GameEntity second = CreatePlayer(_teams.FreeTeam());
            GameEntity third = CreatePlayer(_teams.FreeTeam());

            Assert.That(_teamRelation.AreAllies(first, second), Is.False);
            Assert.That(_teamRelation.AreAllies(first, third), Is.False);
            Assert.That(_teamRelation.AreAllies(second, third), Is.False);
        }

        [Test]
        public void LeavingPlayer_FreesItsTeamForTheNextOne()
        {
            CreatePlayer(_teams.FreeTeam());
            GameEntity leaving = CreatePlayer(_teams.FreeTeam());
            byte freedTeam = leaving.teamId.Value;
            leaving.Destroy();

            Assert.That(_teams.FreeTeam(), Is.EqualTo(freedTeam));
        }

        [Test]
        public void NextTeam_JoinsTheOtherPlayerAndThenReturnsToATeamOfItsOwn()
        {
            GameEntity first = CreatePlayer(_teams.FreeTeam());
            GameEntity second = CreatePlayer(_teams.FreeTeam());

            second.ReplaceTeamId(_teams.NextTeamFor(second));

            Assert.That(_teamRelation.AreAllies(first, second), Is.True, "First press joins the other player's team");

            second.ReplaceTeamId(_teams.NextTeamFor(second));

            Assert.That(_teamRelation.AreAllies(first, second), Is.False, "Second press returns to the original team");
        }

        [Test]
        public void NextTeam_ForTheOnlyPlayer_KeepsItsTeam()
        {
            GameEntity alone = CreatePlayer(_teams.FreeTeam());
            byte team = alone.teamId.Value;

            Assert.That(_teams.NextTeamFor(alone), Is.EqualTo(team));
        }

        private GameEntity CreatePlayer(byte teamId)
        {
            GameEntity entity = _contexts.game.CreateEntity();
            entity.isPlayer = true;
            entity.AddTeamId(teamId);

            return entity;
        }
    }
}

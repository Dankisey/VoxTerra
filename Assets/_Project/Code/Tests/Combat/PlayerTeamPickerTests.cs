using _Project.Code.Shared.Gameplay.Features.Health;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Каждый игрок появляется в своей команде, а отладочная F9 умеет встать к другому и вернуться.</summary>
    [TestFixture]
    public sealed class PlayerTeamPickerTests
    {
        private Contexts _contexts;
        private PlayerTeamPicker _teams;

        [SetUp]
        public void SetUp()
        {
            _contexts = new Contexts();
            _teams = new PlayerTeamPicker(_contexts);
        }

        /// <remarks>
        /// Раньше все появлялись в команде 0, и союзником считался любой: пинок и метка второго
        /// игрока не видели, а клич раздавал ему бафы.
        /// </remarks>
        [Test]
        public void EveryNewPlayer_GetsATeamOfItsOwn()
        {
            GameEntity first = CreatePlayer(_teams.FreeTeam());
            GameEntity second = CreatePlayer(_teams.FreeTeam());
            GameEntity third = CreatePlayer(_teams.FreeTeam());

            Assert.That(TeamRelation.AreAllies(first, second), Is.False);
            Assert.That(TeamRelation.AreAllies(first, third), Is.False);
            Assert.That(TeamRelation.AreAllies(second, third), Is.False);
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

            Assert.That(TeamRelation.AreAllies(first, second), Is.True, "первое нажатие ставит к другому игроку");

            second.ReplaceTeamId(_teams.NextTeamFor(second));

            Assert.That(TeamRelation.AreAllies(first, second), Is.False, "второе возвращает в свою команду");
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

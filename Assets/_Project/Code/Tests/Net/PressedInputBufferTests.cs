using _Project.Code.Client.Features.Input;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    /// <remarks>
    /// Накопленное забирает только мост своего персонажа, а он появляется после спавна. Без срока годности
    /// щелчок, делающий окно активным, доживал до спавна, и персонаж начинал игру ударом.
    /// </remarks>
    [TestFixture]
    public sealed class PressedInputBufferTests
    {
        private const float TICK = SimulationTime.TICK_DELTA;
        private const float START_TIME = 10f;

        private PressedInputBuffer _buffer;

        [SetUp]
        public void SetUp()
        {
            _buffer = new PressedInputBuffer();
        }

        [Test]
        public void EmptyBuffer_GivesNothing()
        {
            Assert.AreEqual(PlayerInputButtons.None, _buffer.Consume());
        }

        [Test]
        public void PressBetweenTicks_SurvivesUntilTheTick()
        {
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME);
            _buffer.DropStale(START_TIME + TICK);

            Assert.AreEqual(PlayerInputButtons.PrimaryAttack, _buffer.Consume());
        }

        [Test]
        public void Consume_EmptiesTheBuffer()
        {
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME);
            _buffer.Consume();

            Assert.AreEqual(PlayerInputButtons.None, _buffer.Consume());
        }

        [Test]
        public void SeveralPresses_AreGivenTogether()
        {
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME);
            _buffer.Add(PlayerInputButtons.Dodge, START_TIME);

            Assert.AreEqual(PlayerInputButtons.PrimaryAttack | PlayerInputButtons.Dodge, _buffer.Consume());
        }

        [Test]
        public void PressNobodyTookForLong_IsDropped()
        {
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME);
            _buffer.DropStale(START_TIME + 10f * TICK);

            Assert.AreEqual(PlayerInputButtons.None, _buffer.Consume());
        }

        [Test]
        public void LaterPress_DoesNotKeepTheOlderOneAlive()
        {
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME);
            _buffer.Add(PlayerInputButtons.Dodge, START_TIME + TICK);
            _buffer.DropStale(START_TIME + 10f * TICK);

            Assert.AreEqual(PlayerInputButtons.None, _buffer.Consume());
        }

        [Test]
        public void PressAfterDrop_IsKeptAgain()
        {
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME);
            _buffer.DropStale(START_TIME + 10f * TICK);
            _buffer.Add(PlayerInputButtons.PrimaryAttack, START_TIME + 10f * TICK);
            _buffer.DropStale(START_TIME + 10f * TICK + TICK);

            Assert.AreEqual(PlayerInputButtons.PrimaryAttack, _buffer.Consume());
        }
    }
}

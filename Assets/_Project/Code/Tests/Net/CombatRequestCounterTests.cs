using _Project.Code.Client.Features.Input;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class CombatRequestCounterTests
    {
        private const uint ATTACKER = 1u;

        [Test]
        public void HeldAttackCombo_EveryStrikeIsAcceptedByTheServer()
        {
            CombatRequestCounter counter = new CombatRequestCounter();
            CombatHistory history = new CombatHistory();

            ushort clickedStrike = counter.Advance(PlayerInputButtons.PrimaryAttack, PlayerInputButtons.PrimaryAttack);
            bool isFirstAccepted = history.TryAcceptAction(10u, ATTACKER, 1u, 10u, clickedStrike);

            ushort heldStrike = clickedStrike;

            for (int tick = 11; tick <= 30; tick++)
                heldStrike = counter.Advance(PlayerInputButtons.None, PlayerInputButtons.PrimaryAttack);

            bool isSecondAccepted = history.TryAcceptAction(30u, ATTACKER, 2u, 30u, heldStrike);

            Assert.That(isFirstAccepted, Is.True);
            Assert.That(isSecondAccepted, Is.True);
        }

        [Test]
        public void IdleTicks_KeepTheRequestNumber()
        {
            CombatRequestCounter counter = new CombatRequestCounter();
            ushort clicked = counter.Advance(PlayerInputButtons.PrimaryAttack, PlayerInputButtons.None);

            ushort idle = counter.Advance(PlayerInputButtons.None, PlayerInputButtons.None);

            Assert.That(idle, Is.EqualTo(clicked));
        }

        [Test]
        public void ResentStrike_IsStillRejectedAsReplay()
        {
            CombatRequestCounter counter = new CombatRequestCounter();
            CombatHistory history = new CombatHistory();
            ushort strike = counter.Advance(PlayerInputButtons.PrimaryAttack, PlayerInputButtons.None);

            history.TryAcceptAction(10u, ATTACKER, 1u, 10u, strike);
            bool isResentAccepted = history.TryAcceptAction(12u, ATTACKER, 2u, 12u, strike);

            Assert.That(isResentAccepted, Is.False);
        }
    }
}

using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using NUnit.Framework;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Фазы действия без игрока: то, на что опирается и шаг владельца, и серверный моб.</summary>
    [TestFixture]
    public sealed class CombatActionStateMachineTests
    {
        private const uint START_TICK = 10u;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 2;
        private const int RECOVERY_TICKS = 4;
        private const int STAGGER_TICKS = 30;

        [Test]
        public void Strike_GoesThroughWindupActiveRecoveryAndEnds()
        {
            CombatActionState action = StartedStrike();
            CombatActionPhase[] phases = new CombatActionPhase[WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS + 1];

            for (uint tick = START_TICK; tick < START_TICK + phases.Length; tick++)
            {
                phases[tick - START_TICK] = (CombatActionPhase)action.PhaseIndex;
                action = CombatActionStateMachine.AdvanceStrike(action, tick, ACTIVE_TICKS, RECOVERY_TICKS);
            }

            Assert.That(phases, Is.EqualTo(new[]
            {
                CombatActionPhase.Windup, CombatActionPhase.Windup, CombatActionPhase.Windup,
                CombatActionPhase.Active, CombatActionPhase.Active,
                CombatActionPhase.Recovery, CombatActionPhase.Recovery, CombatActionPhase.Recovery, CombatActionPhase.Recovery,
                CombatActionPhase.Neutral
            }));
            Assert.That(CombatActionStateMachine.CanStartAction(action), Is.True);
        }

        [Test]
        public void Started_CountsLaunchesSoOneActionNeverHitsTwice()
        {
            CombatActionState first = StartedStrike();
            CombatActionState ended = CombatActionStateMachine.Ended(first);
            CombatActionState second = CombatActionStateMachine.Started(
                ended,
                CombatActionId.Ability,
                CombatActionPhase.Windup,
                START_TICK,
                START_TICK + WINDUP_TICKS
            );

            Assert.That(ended.ActionInstanceId, Is.EqualTo(first.ActionInstanceId));
            Assert.That(second.ActionInstanceId, Is.EqualTo(first.ActionInstanceId + 1u));
        }

        [Test]
        public void Stagger_ForbidsANewActionUntilItsLastTickPasses()
        {
            CombatActionState action = CombatActionStateMachine.Staggered(StartedStrike(), START_TICK, STAGGER_TICKS);
            uint lastStaggerTick = START_TICK + STAGGER_TICKS - 1u;

            for (uint tick = START_TICK; tick < lastStaggerTick; tick++)
            {
                action = CombatActionStateMachine.AdvanceStagger(action, tick);

                Assert.That(CombatActionStateMachine.CanStartAction(action), Is.False, "прерывание кончилось на тике " + tick);
            }

            action = CombatActionStateMachine.AdvanceStagger(action, lastStaggerTick);

            Assert.That(CombatActionStateMachine.CanStartAction(action), Is.True);
        }

        /// <remarks>
        /// Раньше дольший срок хранил отдельный компонент, а фаза бралась от последнего прерывания:
        /// короткое прерывание поверх длинного отпускало атакующего раньше срока.
        /// </remarks>
        [Test]
        public void Stagger_ShorterSecondStaggerKeepsTheLongerEnd()
        {
            const int SHORT_STAGGER_TICKS = 5;
            const uint LATER_TICK = START_TICK + 2u;

            CombatActionState longStagger = CombatActionStateMachine.Staggered(StartedStrike(), START_TICK, STAGGER_TICKS);
            CombatActionState both = CombatActionStateMachine.Staggered(longStagger, LATER_TICK, SHORT_STAGGER_TICKS);

            Assert.That(both.PhaseEndsAtTick, Is.EqualTo(longStagger.PhaseEndsAtTick));
        }

        [Test]
        public void Dead_ForbidsAnyNewAction()
        {
            CombatActionState dead = CombatActionStateMachine.Died(StartedStrike(), START_TICK);

            Assert.That(CombatActionStateMachine.IsDead(dead), Is.True);
            Assert.That(CombatActionStateMachine.CanStartAction(dead), Is.False);
        }

        [Test]
        public void EndedEarly_AllowsANewActionAtOnce()
        {
            CombatActionState stopped = CombatActionStateMachine.EndedEarly(StartedStrike(), START_TICK);

            Assert.That(CombatActionStateMachine.CanStartAction(stopped), Is.True);
        }

        private static CombatActionState StartedStrike()
        {
            return CombatActionStateMachine.Started(
                CombatActionStateMachine.Idle,
                CombatActionId.Ability,
                CombatActionPhase.Windup,
                START_TICK,
                START_TICK + WINDUP_TICKS
            );
        }
    }
}

using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using NUnit.Framework;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CombatActionStateMachineTests
    {
        private const uint START_TICK = 10u;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 2;
        private const int RECOVERY_TICKS = 4;
        private const int STAGGER_TICKS = 30;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CombatActionStateMachineTests()
        {
            _characterCapabilityRules = _testComposition.Get<CharacterCapabilityRules>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
        }

        [Test]
        public void Strike_GoesThroughWindupActiveRecoveryAndEnds()
        {
            CombatActionState action = StartedStrike();
            CombatActionPhase[] phases = new CombatActionPhase[WINDUP_TICKS + ACTIVE_TICKS + RECOVERY_TICKS + 1];

            for (uint tick = START_TICK; tick < START_TICK + phases.Length; tick++)
            {
                phases[tick - START_TICK] = (CombatActionPhase)action.PhaseIndex;
                action = _combatActionStateMachine.AdvanceStrike(action, tick, ACTIVE_TICKS, RECOVERY_TICKS);
            }

            Assert.That(phases, Is.EqualTo(new[]
            {
                CombatActionPhase.Windup, CombatActionPhase.Windup, CombatActionPhase.Windup,
                CombatActionPhase.Active, CombatActionPhase.Active,
                CombatActionPhase.Recovery, CombatActionPhase.Recovery, CombatActionPhase.Recovery, CombatActionPhase.Recovery,
                CombatActionPhase.Neutral
            }));
            Assert.That(_combatActionStateMachine.CanStartAction(action), Is.True);
        }

        [Test]
        public void Started_CountsLaunchesSoOneActionNeverHitsTwice()
        {
            CombatActionState first = StartedStrike();
            CombatActionState ended = _combatActionStateMachine.Ended(first);
            CombatActionState second = _combatActionStateMachine.Started(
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
            CombatActionState action = _combatActionStateMachine.Staggered(StartedStrike(), START_TICK, STAGGER_TICKS);
            uint lastStaggerTick = START_TICK + STAGGER_TICKS - 1u;

            for (uint tick = START_TICK; tick < lastStaggerTick; tick++)
            {
                action = _combatActionStateMachine.AdvanceStagger(action, tick);

                Assert.That(_combatActionStateMachine.CanStartAction(action), Is.False, "Interruption ended at tick " + tick);
            }

            action = _combatActionStateMachine.AdvanceStagger(action, lastStaggerTick);

            Assert.That(_combatActionStateMachine.CanStartAction(action), Is.True);
        }

        [Test]
        public void Stagger_ShorterSecondStaggerKeepsTheLongerEnd()
        {
            const int SHORT_STAGGER_TICKS = 5;
            const uint LATER_TICK = START_TICK + 2u;

            CombatActionState longStagger = _combatActionStateMachine.Staggered(StartedStrike(), START_TICK, STAGGER_TICKS);
            CombatActionState both = _combatActionStateMachine.Staggered(longStagger, LATER_TICK, SHORT_STAGGER_TICKS);

            Assert.That(both.PhaseEndsAtTick, Is.EqualTo(longStagger.PhaseEndsAtTick));
        }

        [Test]
        public void Dead_ForbidsAnyNewAction()
        {
            CombatActionState dead = _combatActionStateMachine.Died(StartedStrike(), START_TICK);

            Assert.That(_characterCapabilityRules.IsDead(dead), Is.True);
            Assert.That(_combatActionStateMachine.CanStartAction(dead), Is.False);
        }

        [Test]
        public void EndedEarly_AllowsANewActionAtOnce()
        {
            CombatActionState stopped = _combatActionStateMachine.EndedEarly(StartedStrike(), START_TICK);

            Assert.That(_combatActionStateMachine.CanStartAction(stopped), Is.True);
        }

        private CombatActionState StartedStrike()
        {
            return _testComposition.Get<CombatActionStateMachine>().Started(
                _testComposition.Get<CombatActionStateMachine>().Idle,
                CombatActionId.Ability,
                CombatActionPhase.Windup,
                START_TICK,
                START_TICK + WINDUP_TICKS
            );
        }
    }
}

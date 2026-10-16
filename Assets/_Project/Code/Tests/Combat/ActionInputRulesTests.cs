using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    /// <remarks>
    /// Действия здесь свои, а не лук и катана из каталога: правило обязано работать на любых числах,
    /// а не только на тех, под которые его писали.
    /// </remarks>
    [TestFixture]
    public sealed class ActionInputRulesTests
    {
        private const ushort CHARGED_ACTION_ID = 901;
        private const ushort COMBO_STRIKE_ID = 902;
        private const ushort PLAIN_ACTION_ID = 903;
        private const int MIN_CHARGE_TICKS = 4;
        private const int MAX_CHARGE_TICKS = 10;
        private const int ACTIVE_TICKS = 1;
        private const int RECOVERY_TICKS = 3;
        private const float MOVEMENT_MULTIPLIER = 0.25f;
        private const float MIN_SPEED = 10f;
        private const float MAX_SPEED = 40f;
        private const float MIN_DAMAGE_MULTIPLIER = 0.2f;
        private const float MAX_DAMAGE_MULTIPLIER = 1.5f;
        private const uint STARTED_AT_TICK = 20u;
        private const uint BUFFER_TICKS = 15u;
        private const int SHOT_DELAY_TICKS = 0;
        private const int NO_WINDUP_TICKS = 0;

        private CombatActionDefinition _charged;
        private ChargedShotCombatEffectData _shot;
        private ChargeHoldRuleData _charge;
        private CombatActionDefinition _comboStrike;
        private CombatActionDefinition _plainStrike;

        [SetUp]
        public void SetUp()
        {
            _charge = new ChargeHoldRuleData(MIN_CHARGE_TICKS, MAX_CHARGE_TICKS, MOVEMENT_MULTIPLIER);
            _shot = new ChargedShotCombatEffectData(null, MIN_SPEED, MAX_SPEED, MIN_DAMAGE_MULTIPLIER, MAX_DAMAGE_MULTIPLIER);
            _charged = CombatActionDefinition.Create(
                CHARGED_ACTION_ID,
                new ActionInstructionData(
                    new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, SHOT_DELAY_TICKS),
                    new SelfCombatTargetingData(),
                    _shot
                )
            )
                .WithWindupTicks(NO_WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS)
                .WithHoldRules(_charge)
                .WithReleaseRules(
                    new CancelBelowChargeReleaseRuleData(MIN_CHARGE_TICKS),
                    new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active)
                );
            _comboStrike = CombatActionDefinition.Create(COMBO_STRIKE_ID)
                .WithHoldRules(new ContinueComboHoldRuleData());
            _plainStrike = CombatActionDefinition.Create(PLAIN_ACTION_ID);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_charged);
            Object.DestroyImmediate(_comboStrike);
            Object.DestroyImmediate(_plainStrike);
        }

        [Test]
        public void NewAction_StartsOnPressByDefault()
        {
            Assert.That(ActionInputRules.StartsOnPress(_plainStrike), Is.True);
        }

        [Test]
        public void ChargedAction_StartsDrawingWithoutAnEnd()
        {
            CombatActionState action = StartedCharge();

            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
            Assert.That(ActionCharge.IsCharging(action), Is.True);
            Assert.That(action.DefinitionId, Is.EqualTo(CHARGED_ACTION_ID));
        }

        [Test]
        public void EarlyRelease_CancelsTheAction()
        {
            uint tooEarly = STARTED_AT_TICK + MIN_CHARGE_TICKS - 1u;

            CombatActionState action = CombatActionStateMachine.AdvanceCharge(StartedCharge(), tooEarly, _charged, false);

            Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void ReleaseAfterTheMinimum_GoesToTheRulePhaseInTheSameTick()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS;

            CombatActionState action = CombatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Release));
            Assert.That(action.PhaseStartedAtTick, Is.EqualTo(releaseTick));
            Assert.That(action.ReleasedAtTick, Is.EqualTo(releaseTick));
        }

        [Test]
        public void HoldingPastTheFullCharge_KeepsTheActionHolding()
        {
            uint longAfterFull = STARTED_AT_TICK + MAX_CHARGE_TICKS + 50u;

            CombatActionState action = CombatActionStateMachine.AdvanceCharge(StartedCharge(), longAfterFull, _charged, true);

            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Hold));
            Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
        }

        [Test]
        public void FullCharge_GivesFullStrength()
        {
            uint releaseTick = STARTED_AT_TICK + MAX_CHARGE_TICKS + 50u;
            CombatActionState action = CombatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            float charge = ChargedShots.ChargeAtRelease(_charged, action);

            Assert.That(charge, Is.EqualTo(1f));
            Assert.That(ChargedShots.SpeedOf(_shot, charge), Is.EqualTo(MAX_SPEED));
            Assert.That(ChargedShots.DamageMultiplierOf(_shot, charge), Is.EqualTo(MAX_DAMAGE_MULTIPLIER));
        }

        [Test]
        public void WeakestCharge_GivesWeakestStrength()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS;
            CombatActionState action = CombatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            float charge = ChargedShots.ChargeAtRelease(_charged, action);

            Assert.That(charge, Is.EqualTo(0f));
            Assert.That(ChargedShots.SpeedOf(_shot, charge), Is.EqualTo(MIN_SPEED));
            Assert.That(ChargedShots.DamageMultiplierOf(_shot, charge), Is.EqualTo(MIN_DAMAGE_MULTIPLIER));
        }

        [Test]
        public void ChargedInstruction_FiresOnlyInTheTickOfTheRelease()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS + 2u;
            ActionTriggerData trigger = _charged.Instructions[0].Trigger;
            CombatActionState charging = StartedCharge();
            CombatActionState released = CombatActionStateMachine.AdvanceCharge(charging, releaseTick, _charged, false);

            Assert.That(ActionTriggerClock.FiresAt(trigger, _charged, charging, releaseTick), Is.False, "сработало, пока заряд копится");
            Assert.That(ActionTriggerClock.FiresAt(trigger, _charged, released, releaseTick), Is.True, "не сработало в тик отпускания");
            Assert.That(ActionTriggerClock.FiresAt(trigger, _charged, released, releaseTick + 1u), Is.False, "сработало после отпускания");
        }

        /// <remarks>Иначе инструкция отхода сработала бы в тик, когда машина фаз держит действие в другой фазе.</remarks>
        [Test]
        public void RecoveryAfterRelease_StartsWhereTheMachineStartsIt()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS;
            CombatActionState action = CombatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            for (uint tick = releaseTick + 1u; action.PhaseIndex != (byte)CombatActionPhase.Recovery; tick++)
                action = CombatActionStateMachine.AdvanceAction(action, tick, _charged);

            bool hasRecovery = CombatActionTimeline.TryGetPhaseStartTick(_charged, action, ActionTriggerPhase.Recovery, out uint recoveryStartTick);

            Assert.That(hasRecovery, Is.True);
            Assert.That(recoveryStartTick, Is.EqualTo(action.PhaseStartedAtTick));
        }

        [Test]
        public void Hold_StartsNoComboOnItsOwn()
        {
            PlayerSimulationState idle = default(PlayerSimulationState);

            PlayerSimulationState state = PlayerInputBufferFiller.Fill(idle, Held(STARTED_AT_TICK), BUFFER_TICKS, null);

            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void Hold_ContinuesTheComboForOneTickFromAnEmptyBuffer()
        {
            PlayerSimulationState striking = Striking(_comboStrike);

            PlayerSimulationState state = PlayerInputBufferFiller.Fill(striking, Held(STARTED_AT_TICK), BUFFER_TICKS, _comboStrike);

            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.PrimaryAttack));
            Assert.That(state.BufferedInputUntilTick, Is.EqualTo(STARTED_AT_TICK + 1u));
        }

        [Test]
        public void Hold_LeavesAFullBufferAsItIs()
        {
            PlayerSimulationState striking = Striking(_comboStrike);
            striking.BufferedButtons = PlayerInputButtons.Dodge;
            striking.BufferedInputUntilTick = STARTED_AT_TICK + BUFFER_TICKS;

            PlayerSimulationState state = PlayerInputBufferFiller.Fill(striking, Held(STARTED_AT_TICK), BUFFER_TICKS, _comboStrike);

            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(state.BufferedInputUntilTick, Is.EqualTo(STARTED_AT_TICK + BUFFER_TICKS));
        }

        [Test]
        public void Hold_WithoutTheContinueRule_ContinuesNothing()
        {
            PlayerSimulationState striking = Striking(_plainStrike);

            PlayerSimulationState state = PlayerInputBufferFiller.Fill(striking, Held(STARTED_AT_TICK), BUFFER_TICKS, _plainStrike);

            Assert.That(state.BufferedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void Validator_RejectsReleaseRulesWithoutACharge()
        {
            CombatActionDefinition releaseOnly = CombatActionDefinition.Create(PLAIN_ACTION_ID)
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));
            List<string> errors = new List<string>();

            ActionInputRulesValidator.Validate(releaseOnly, "test", errors);

            Assert.That(errors, Is.Not.Empty);
            Object.DestroyImmediate(releaseOnly);
        }

        [Test]
        public void Validator_RejectsAChargeThatNoReleaseEnds()
        {
            CombatActionDefinition endless = CombatActionDefinition.Create(PLAIN_ACTION_ID)
                .WithHoldRules(new ChargeHoldRuleData(MIN_CHARGE_TICKS, MAX_CHARGE_TICKS, MOVEMENT_MULTIPLIER));
            List<string> errors = new List<string>();

            ActionInputRulesValidator.Validate(endless, "test", errors);

            Assert.That(errors, Is.Not.Empty);
            Object.DestroyImmediate(endless);
        }

        private CombatActionState StartedCharge()
        {
            return CombatActionStateMachine.StartedAction(CombatActionStateMachine.Idle, CombatActionId.Bow, _charged, STARTED_AT_TICK);
        }

        private static PlayerSimulationState Striking(CombatActionDefinition strike)
        {
            return new PlayerSimulationState
            {
                Action = CombatActionStateMachine.StartedAction(CombatActionStateMachine.Idle, CombatActionId.Katana, strike, STARTED_AT_TICK - 1u)
            };
        }

        private static InputCommand Held(uint tick)
        {
            return new InputCommand(tick, default(float2), 0f, 0f, false, PlayerInputButtons.PrimaryAttack, PlayerInputButtons.None, 0, 0);
        }
    }
}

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
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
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
        private readonly ActionCharge _actionCharge;
        private readonly ActionInputRules _actionInputRules;
        private readonly ActionInputRulesValidator _actionInputRulesValidator;
        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly ChargedShots _chargedShots;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly CombatActionTimeline _combatActionTimeline;
        private readonly PlayerInputBufferFiller _playerInputBufferFiller;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ActionInputRulesTests()
        {
            _actionCharge = _testComposition.Get<ActionCharge>();
            _actionInputRules = _testComposition.Get<ActionInputRules>();
            _actionInputRulesValidator = _testComposition.Get<ActionInputRulesValidator>();
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _chargedShots = _testComposition.Get<ChargedShots>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatActionStateMachine = _testComposition.Get<CombatActionStateMachine>();
            _combatActionTimeline = _testComposition.Get<CombatActionTimeline>();
            _playerInputBufferFiller = _testComposition.Get<PlayerInputBufferFiller>();
        }

        [SetUp]
        public void SetUp()
        {
            _charge = new ChargeHoldRuleData(MIN_CHARGE_TICKS, MAX_CHARGE_TICKS, MOVEMENT_MULTIPLIER);
            _shot = new ChargedShotCombatEffectData(null, MIN_SPEED, MAX_SPEED, MIN_DAMAGE_MULTIPLIER, MAX_DAMAGE_MULTIPLIER);
            _charged = _combatActionDefinitionCreator.Create(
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
            _comboStrike = _combatActionDefinitionCreator.Create(COMBO_STRIKE_ID)
                .WithHoldRules(new ContinueComboHoldRuleData());
            _plainStrike = _combatActionDefinitionCreator.Create(PLAIN_ACTION_ID);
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
            Assert.That(_actionInputRules.StartsOnPress(_plainStrike), Is.True);
        }

        [Test]
        public void ChargedAction_StartsDrawingWithoutAnEnd()
        {
            CombatActionState action = StartedCharge();

            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Draw));
            Assert.That(_actionCharge.IsCharging(action), Is.True);
            Assert.That(action.DefinitionId, Is.EqualTo(CHARGED_ACTION_ID));
        }

        [Test]
        public void EarlyRelease_CancelsTheAction()
        {
            uint tooEarly = STARTED_AT_TICK + MIN_CHARGE_TICKS - 1u;

            CombatActionState action = _combatActionStateMachine.AdvanceCharge(StartedCharge(), tooEarly, _charged, false);

            Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.None));
            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Neutral));
        }

        [Test]
        public void ReleaseAfterTheMinimum_GoesToTheRulePhaseInTheSameTick()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS;

            CombatActionState action = _combatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Release));
            Assert.That(action.PhaseStartedAtTick, Is.EqualTo(releaseTick));
            Assert.That(action.ReleasedAtTick, Is.EqualTo(releaseTick));
        }

        [Test]
        public void HoldingPastTheFullCharge_KeepsTheActionHolding()
        {
            uint longAfterFull = STARTED_AT_TICK + MAX_CHARGE_TICKS + 50u;

            CombatActionState action = _combatActionStateMachine.AdvanceCharge(StartedCharge(), longAfterFull, _charged, true);

            Assert.That(action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Hold));
            Assert.That(action.ActionId, Is.EqualTo((ushort)CombatActionId.Bow));
        }

        [Test]
        public void FullCharge_GivesFullStrength()
        {
            uint releaseTick = STARTED_AT_TICK + MAX_CHARGE_TICKS + 50u;
            CombatActionState action = _combatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            float charge = _chargedShots.ChargeAtRelease(_charged, action);

            Assert.That(charge, Is.EqualTo(1f));
            Assert.That(_chargedShots.SpeedOf(_shot, charge), Is.EqualTo(MAX_SPEED));
            Assert.That(_chargedShots.DamageMultiplierOf(_shot, charge), Is.EqualTo(MAX_DAMAGE_MULTIPLIER));
        }

        [Test]
        public void WeakestCharge_GivesWeakestStrength()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS;
            CombatActionState action = _combatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            float charge = _chargedShots.ChargeAtRelease(_charged, action);

            Assert.That(charge, Is.EqualTo(0f));
            Assert.That(_chargedShots.SpeedOf(_shot, charge), Is.EqualTo(MIN_SPEED));
            Assert.That(_chargedShots.DamageMultiplierOf(_shot, charge), Is.EqualTo(MIN_DAMAGE_MULTIPLIER));
        }

        [Test]
        public void ChargedInstruction_FiresOnlyInTheTickOfTheRelease()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS + 2u;
            ActionTriggerData trigger = _charged.Instructions[0].Trigger;
            CombatActionState charging = StartedCharge();
            CombatActionState released = _combatActionStateMachine.AdvanceCharge(charging, releaseTick, _charged, false);

            Assert.That(_actionTriggerClock.FiresAt(trigger, _charged, charging, releaseTick), Is.False, "Fired while charging");
            Assert.That(
                _actionTriggerClock.FiresAt(trigger, _charged, released, releaseTick), Is.True, "Did not fire on the release tick");
            Assert.That(_actionTriggerClock.FiresAt(trigger, _charged, released, releaseTick + 1u), Is.False, "Fired after release");
        }

        [Test]
        public void RecoveryAfterRelease_StartsWhereTheMachineStartsIt()
        {
            uint releaseTick = STARTED_AT_TICK + MIN_CHARGE_TICKS;
            CombatActionState action = _combatActionStateMachine.AdvanceCharge(StartedCharge(), releaseTick, _charged, false);

            for (uint tick = releaseTick + 1u; action.PhaseIndex != (byte)CombatActionPhase.Recovery; tick++)
                action = _combatActionStateMachine.AdvanceAction(action, tick, _charged);

            bool hasRecovery = _combatActionTimeline.TryGetPhaseStartTick(_charged, action, ActionTriggerPhase.Recovery, out uint recoveryStartTick);

            Assert.That(hasRecovery, Is.True);
            Assert.That(recoveryStartTick, Is.EqualTo(action.PhaseStartedAtTick));
        }

        [Test]
        public void Hold_StartsNoComboOnItsOwn()
        {
            PlayerSimulationState idle = default(PlayerSimulationState);

            PlayerSimulationState state = _playerInputBufferFiller.Fill(idle, Held(STARTED_AT_TICK), BUFFER_TICKS, null);

            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void Hold_ContinuesTheComboForOneTickFromAnEmptyBuffer()
        {
            PlayerSimulationState striking = Striking(_comboStrike);

            PlayerSimulationState state = _playerInputBufferFiller.Fill(striking, Held(STARTED_AT_TICK), BUFFER_TICKS, _comboStrike);

            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.PrimaryAttack));
            Assert.That(state.Combat.BufferedInputUntilTick, Is.EqualTo(STARTED_AT_TICK + 1u));
        }

        [Test]
        public void Hold_LeavesAFullBufferAsItIs()
        {
            PlayerSimulationState striking = Striking(_comboStrike);
            striking.Combat.BufferedButtons = PlayerInputButtons.Dodge;
            striking.Combat.BufferedInputUntilTick = STARTED_AT_TICK + BUFFER_TICKS;

            PlayerSimulationState state = _playerInputBufferFiller.Fill(striking, Held(STARTED_AT_TICK), BUFFER_TICKS, _comboStrike);

            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(state.Combat.BufferedInputUntilTick, Is.EqualTo(STARTED_AT_TICK + BUFFER_TICKS));
        }

        [Test]
        public void Hold_WithoutTheContinueRule_ContinuesNothing()
        {
            PlayerSimulationState striking = Striking(_plainStrike);

            PlayerSimulationState state = _playerInputBufferFiller.Fill(striking, Held(STARTED_AT_TICK), BUFFER_TICKS, _plainStrike);

            Assert.That(state.Combat.BufferedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void Validator_RejectsReleaseRulesWithoutACharge()
        {
            CombatActionDefinition releaseOnly = _combatActionDefinitionCreator.Create(PLAIN_ACTION_ID)
                .WithReleaseRules(new GoToPhaseReleaseRuleData(ActionTriggerPhase.Active));
            List<string> errors = new List<string>();
            _actionInputRulesValidator.Validate(releaseOnly, "test", errors);

            Assert.That(errors, Is.Not.Empty);
            Object.DestroyImmediate(releaseOnly);
        }

        [Test]
        public void Validator_RejectsAChargeThatNoReleaseEnds()
        {
            CombatActionDefinition endless = _combatActionDefinitionCreator.Create(PLAIN_ACTION_ID)
                .WithHoldRules(new ChargeHoldRuleData(MIN_CHARGE_TICKS, MAX_CHARGE_TICKS, MOVEMENT_MULTIPLIER));
            List<string> errors = new List<string>();
            _actionInputRulesValidator.Validate(endless, "test", errors);

            Assert.That(errors, Is.Not.Empty);
            Object.DestroyImmediate(endless);
        }

        private CombatActionState StartedCharge()
        {
            return _combatActionStateMachine.StartedAction(_combatActionStateMachine.Idle, CombatActionId.Bow, _charged, STARTED_AT_TICK);
        }

        private PlayerSimulationState Striking(CombatActionDefinition strike)
        {
            return new PlayerSimulationState
            {
                Combat = { Action = _testComposition.Get<CombatActionStateMachine>().StartedAction(_testComposition.Get<CombatActionStateMachine>().Idle, CombatActionId.Katana, strike, STARTED_AT_TICK - 1u) },
            };
        }

        private InputCommand Held(uint tick)
        {
            return new InputCommand(tick, default(float2), 0f, 0f, false, PlayerInputButtons.PrimaryAttack, PlayerInputButtons.None, 0, 0);
        }
    }
}

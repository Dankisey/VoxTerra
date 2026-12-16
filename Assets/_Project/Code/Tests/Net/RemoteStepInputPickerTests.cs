using System.Collections.Generic;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class RemoteStepInputPickerTests
    {
        private const uint FIRST_SERVER_TICK = 5000u;
        private const uint HONEST_DELAY_TICKS = 4u;
        private const uint FIRST_CLAIM = FIRST_SERVER_TICK - HONEST_DELAY_TICKS;
        private const int STEADY_TICKS = 3;
        private const int CASCADE_TICKS = 3;
        private const ushort ACTION_ID = 501;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 4;
        private const int RECOVERY_TICKS = 5;
        private const int STRIKE_DELAY_TICKS = 1;
        private const float HEAL = 1f;

        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        private CombatActionDefinition _action;
        private RemoteStepInputPicker _picker;
        private uint _serverTick;
        private uint _nextOwnerClaim;
        private ushort _nextRequestId;

        public RemoteStepInputPickerTests()
        {
            _actionTriggerClock = _testComposition.Get<ActionTriggerClock>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            ActionInstructionData strike = new ActionInstructionData(
                new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, STRIKE_DELAY_TICKS),
                new SelfCombatTargetingData(),
                new HealCombatEffectData(HEAL)
            );
            _action = _combatActionDefinitionCreator.Create(ACTION_ID, strike)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS)
                .WithRecoveryTicks(RECOVERY_TICKS);
            _picker = new RemoteStepInputPicker(new RemoteInputSanitizer(new LookAngleLimiter()));
            _serverTick = FIRST_SERVER_TICK;
            _nextOwnerClaim = FIRST_CLAIM;
            _nextRequestId = 1;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_action);
        }

        [Test]
        public void SteadyFlow_StepsEveryCommandWithTheOwnerClaim()
        {
            for (int index = 0; index < STEADY_TICKS; index++)
            {
                InputCommand command = NextOwnerCommand();
                InputCommand step = RunServerTick(command);

                Assert.That(step.ClaimedTick, Is.EqualTo(command.ClaimedTick));
            }
        }

        [Test]
        public void StarvedTick_ThenLateCommand_ThenCatchUp_StepsOncePerTickAndRealigns()
        {
            List<uint> stepClaims = new List<uint>();
            stepClaims.Add(RunServerTick(NextOwnerCommand()).ClaimedTick);
            stepClaims.Add(RunServerTick().ClaimedTick);
            InputCommand late = NextOwnerCommand();
            stepClaims.Add(RunServerTick(late).ClaimedTick);

            for (int index = 0; index < CASCADE_TICKS; index++)
                stepClaims.Add(RunServerTick(NextOwnerCommand()).ClaimedTick);

            InputCommand stale = NextOwnerCommand();
            InputCommand fresh = NextOwnerCommand();
            InputCommand catchUpStep = RunServerTick(stale, fresh);
            stepClaims.Add(catchUpStep.ClaimedTick);
            InputCommand afterCatchUp = NextOwnerCommand();
            InputCommand afterCatchUpStep = RunServerTick(afterCatchUp);
            stepClaims.Add(afterCatchUpStep.ClaimedTick);

            AssertGrowByOne(stepClaims);
            Assert.That(catchUpStep.ClaimedTick, Is.EqualTo(fresh.ClaimedTick));
            Assert.That(afterCatchUpStep.ClaimedTick, Is.EqualTo(afterCatchUp.ClaimedTick));
        }

        [Test]
        public void BurstWithoutGap_ThenStarvedTick_RealignsWithTheOwner()
        {
            List<uint> stepClaims = new List<uint>();
            stepClaims.Add(RunServerTick(NextOwnerCommand(), NextOwnerCommand()).ClaimedTick);
            stepClaims.Add(RunServerTick(NextOwnerCommand()).ClaimedTick);
            stepClaims.Add(RunServerTick().ClaimedTick);
            InputCommand late = NextOwnerCommand();
            InputCommand lateStep = RunServerTick(late);
            stepClaims.Add(lateStep.ClaimedTick);

            AssertGrowByOne(stepClaims);
            Assert.That(lateStep.ClaimedTick, Is.EqualTo(late.ClaimedTick));
        }

        [Test]
        public void PressInsideAStaleCommand_FiresOnTheNextStepOnce()
        {
            RunServerTick(NextOwnerCommand());
            RunServerTick();
            InputCommand latePress = NextOwnerCommand(PlayerInputButtons.Dodge);

            InputCommand stepWithPress = RunServerTick(latePress);
            InputCommand nextStep = RunServerTick(NextOwnerCommand());

            Assert.That(stepWithPress.PressedButtons, Is.EqualTo(PlayerInputButtons.Dodge));
            Assert.That(stepWithPress.RequestId, Is.EqualTo(latePress.RequestId));
            Assert.That(nextStep.PressedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void PressInsideASecondCommandOfATick_FiresOnTheNextStepOnce()
        {
            InputCommand first = NextOwnerCommand();
            InputCommand secondWithPress = NextOwnerCommand(PlayerInputButtons.PrimaryAttack);

            InputCommand burstStep = RunServerTick(first, secondWithPress);
            InputCommand nextStep = RunServerTick(NextOwnerCommand());
            InputCommand laterStep = RunServerTick(NextOwnerCommand());

            Assert.That(burstStep.PressedButtons, Is.EqualTo(PlayerInputButtons.None));
            Assert.That(nextStep.PressedButtons, Is.EqualTo(PlayerInputButtons.PrimaryAttack));
            Assert.That(laterStep.PressedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void ClientSendingTwoCommandsPerTick_GetsOneStepPerTick()
        {
            List<uint> stepClaims = new List<uint>();

            for (int index = 0; index < STEADY_TICKS; index++)
                stepClaims.Add(RunServerTick(NextOwnerCommand(), NextOwnerCommand()).ClaimedTick);

            AssertGrowByOne(stepClaims);
        }

        [Test]
        public void FillStep_KeepsMovementAndHeldButtons_WithoutPresses()
        {
            InputCommand running = NextOwnerCommand(PlayerInputButtons.Dodge);
            running.HeldButtons = PlayerInputButtons.Run;
            RunServerTick(running);

            InputCommand fill = RunServerTick();

            Assert.That(fill.MoveAxis, Is.EqualTo(running.MoveAxis));
            Assert.That(fill.HeldButtons, Is.EqualTo(PlayerInputButtons.Run));
            Assert.That(fill.PressedButtons, Is.EqualTo(PlayerInputButtons.None));
        }

        [Test]
        public void PhaseDelayStrike_FiresExactlyOnce_AcrossAGapAndABurst()
        {
            List<uint> stepClaims = new List<uint>();
            stepClaims.Add(RunServerTick(NextOwnerCommand()).ClaimedTick);
            stepClaims.Add(RunServerTick().ClaimedTick);
            stepClaims.Add(RunServerTick(NextOwnerCommand()).ClaimedTick);
            stepClaims.Add(RunServerTick(NextOwnerCommand(), NextOwnerCommand()).ClaimedTick);

            for (int index = 0; index < STEADY_TICKS + WINDUP_TICKS; index++)
                stepClaims.Add(RunServerTick(NextOwnerCommand()).ClaimedTick);

            for (int startIndex = 0; startIndex < stepClaims.Count; startIndex++)
                Assert.That(FiringCount(stepClaims, stepClaims[startIndex]), Is.LessThanOrEqualTo(1));

            Assert.That(FiringCount(stepClaims, stepClaims[0]), Is.EqualTo(1));
        }

        private InputCommand RunServerTick(params InputCommand[] receivedCommands)
        {
            for (int index = 0; index < receivedCommands.Length; index++)
                _picker.Receive(receivedCommands[index], isRealCommand: true);

            bool isStarved = receivedCommands.Length == 0;

            if (isStarved)
                _picker.Receive(default(InputCommand), isRealCommand: false);

            InputCommand stepInput = _picker.TakeStepInput(_serverTick);
            _serverTick++;

            return stepInput;
        }

        private InputCommand NextOwnerCommand(PlayerInputButtons pressed = PlayerInputButtons.None)
        {
            bool hasPress = pressed != PlayerInputButtons.None;

            if (hasPress)
                _nextRequestId++;

            InputCommand command = new InputCommand(
                _nextOwnerClaim,
                new float2(0f, 1f),
                0f,
                0f,
                false,
                PlayerInputButtons.None,
                pressed,
                byte.MinValue,
                _nextRequestId,
                _nextOwnerClaim
            );
            _nextOwnerClaim++;

            return command;
        }

        private void AssertGrowByOne(List<uint> claims)
        {
            for (int index = 1; index < claims.Count; index++)
                Assert.That(claims[index], Is.EqualTo(claims[index - 1] + 1u), $"step {index}");
        }

        private int FiringCount(List<uint> stepClaims, uint actionStartedAtTick)
        {
            ActionTriggerData trigger = _action.Instructions[0].Trigger;
            int firingCount = 0;

            for (int index = 0; index < stepClaims.Count; index++)
            {
                if (_actionTriggerClock.FiresAt(trigger, _action, actionStartedAtTick, stepClaims[index]))
                    firingCount++;
            }

            return firingCount;
        }
    }
}

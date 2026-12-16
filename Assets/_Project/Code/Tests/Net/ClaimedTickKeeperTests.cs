using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Net.Input;
using NUnit.Framework;
using _Project.Code.Editor.Content;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class ClaimedTickKeeperTests
    {
        private const uint FIRST_SOURCE_TICK = 4000u;
        private const ushort ACTION_ID = 501;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 4;
        private const int RECOVERY_TICKS = 5;
        private const int STRIKE_DELAY_TICKS = 1;
        private const float HEAL = 1f;
        private const int COMMAND_COUNT = 20;
        private const uint SOURCE_JUMP_TICKS = 2u;

        private readonly ActionTriggerClock _actionTriggerClock;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private CombatActionDefinition _action;

        public ClaimedTickKeeperTests()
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
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_action);
        }

        [Test]
        public void FirstClaim_TakesTheSourceTick()
        {
            ClaimedTickKeeper keeper = new ClaimedTickKeeper();

            Assert.That(keeper.ClaimNext(FIRST_SOURCE_TICK), Is.EqualTo(FIRST_SOURCE_TICK));
        }

        [TestCase(0u)]
        [TestCase(1u)]
        [TestCase(2u)]
        [TestCase(3u)]
        public void SourceJumpWithinTheSnapDistance_StillClaimsExactlyOneMore(uint sourceStep)
        {
            ClaimedTickKeeper keeper = new ClaimedTickKeeper();
            uint firstClaim = keeper.ClaimNext(FIRST_SOURCE_TICK);

            uint nextClaim = keeper.ClaimNext(FIRST_SOURCE_TICK + sourceStep);

            Assert.That(nextClaim, Is.EqualTo(firstClaim + 1u));
        }

        [Test]
        public void RepeatedSource_StillClaimsExactlyOneMore()
        {
            ClaimedTickKeeper keeper = new ClaimedTickKeeper();
            keeper.ClaimNext(FIRST_SOURCE_TICK);
            keeper.ClaimNext(FIRST_SOURCE_TICK + 1u);

            uint claimAfterRepeat = keeper.ClaimNext(FIRST_SOURCE_TICK + 1u);

            Assert.That(claimAfterRepeat, Is.EqualTo(FIRST_SOURCE_TICK + 2u));
        }

        [Test]
        public void SourceJumpBeyondTheSnapDistance_SnapsOnceAndThenCountsOn()
        {
            ClaimedTickKeeper keeper = new ClaimedTickKeeper();
            keeper.ClaimNext(FIRST_SOURCE_TICK);
            uint farSourceTick = FIRST_SOURCE_TICK + 1u + (uint)ClaimedTickKeeper.SNAP_DISTANCE_TICKS + 1u;

            uint snappedClaim = keeper.ClaimNext(farSourceTick);
            uint followingClaim = keeper.ClaimNext(farSourceTick);

            Assert.That(snappedClaim, Is.EqualTo(farSourceTick));
            Assert.That(followingClaim, Is.EqualTo(farSourceTick + 1u));
        }

        [Test]
        public void SourceFallingBackBeyondTheSnapDistance_SnapsOnce()
        {
            ClaimedTickKeeper keeper = new ClaimedTickKeeper();
            keeper.ClaimNext(FIRST_SOURCE_TICK);
            uint farBehindSourceTick = FIRST_SOURCE_TICK - (uint)ClaimedTickKeeper.SNAP_DISTANCE_TICKS;

            uint snappedClaim = keeper.ClaimNext(farBehindSourceTick);

            Assert.That(snappedClaim, Is.EqualTo(farBehindSourceTick));
        }

        [Test]
        public void PhaseDelayStrike_FiresExactlyOnce_AcrossASourceJump()
        {
            uint[] sourceTicks = SourceTicksWithAJumpAt(WINDUP_TICKS + STRIKE_DELAY_TICKS);

            Assert.That(StrikeFiringCount(sourceTicks), Is.EqualTo(1));
        }

        [Test]
        public void PhaseDelayStrike_FiresExactlyOnce_AcrossARepeatedSourceTick()
        {
            uint[] sourceTicks = SourceTicksWithARepeatAt(WINDUP_TICKS + STRIKE_DELAY_TICKS);

            Assert.That(StrikeFiringCount(sourceTicks), Is.EqualTo(1));
        }

        [Test]
        public void RawSourceTicks_SkipOrRepeatTheStrike()
        {
            uint[] jumping = SourceTicksWithAJumpAt(WINDUP_TICKS + STRIKE_DELAY_TICKS);
            uint[] repeating = SourceTicksWithARepeatAt(WINDUP_TICKS + STRIKE_DELAY_TICKS + 1);

            Assert.That(RawFiringCount(jumping), Is.EqualTo(0));
            Assert.That(RawFiringCount(repeating), Is.EqualTo(2));
        }

        private int StrikeFiringCount(uint[] sourceTicks)
        {
            ClaimedTickKeeper keeper = new ClaimedTickKeeper();
            uint actionStartedAtTick = keeper.ClaimNext(sourceTicks[0]);
            int firingCount = FiringCountAt(actionStartedAtTick, actionStartedAtTick);

            for (int index = 1; index < sourceTicks.Length; index++)
                firingCount += FiringCountAt(actionStartedAtTick, keeper.ClaimNext(sourceTicks[index]));

            return firingCount;
        }

        private int RawFiringCount(uint[] sourceTicks)
        {
            int firingCount = 0;

            for (int index = 0; index < sourceTicks.Length; index++)
                firingCount += FiringCountAt(sourceTicks[0], sourceTicks[index]);

            return firingCount;
        }

        private int FiringCountAt(uint actionStartedAtTick, uint claimedTick)
        {
            ActionTriggerData trigger = _action.Instructions[0].Trigger;
            bool fires = _actionTriggerClock.FiresAt(trigger, _action, actionStartedAtTick, claimedTick);

            return fires ? 1 : 0;
        }

        private uint[] SourceTicksWithAJumpAt(int commandIndex)
        {
            uint[] sourceTicks = new uint[COMMAND_COUNT];

            for (int index = 0; index < COMMAND_COUNT; index++)
            {
                bool isAfterJump = index >= commandIndex;
                uint jump = isAfterJump ? SOURCE_JUMP_TICKS - 1u : 0u;
                sourceTicks[index] = FIRST_SOURCE_TICK + (uint)index + jump;
            }

            return sourceTicks;
        }

        private uint[] SourceTicksWithARepeatAt(int commandIndex)
        {
            uint[] sourceTicks = new uint[COMMAND_COUNT];

            for (int index = 0; index < COMMAND_COUNT; index++)
            {
                bool isAfterRepeat = index >= commandIndex;
                uint repeat = isAfterRepeat ? 1u : 0u;
                sourceTicks[index] = FIRST_SOURCE_TICK + (uint)index - repeat;
            }

            return sourceTicks;
        }
    }
}

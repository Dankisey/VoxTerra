using _Project.Code.Client.Features.Input;
using NUnit.Framework;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class RunLatchTests
    {
        private const float DOUBLE_TAP_SECONDS = 0.3f;
        private const float QUICK_GAP = 0.2f;
        private const float SLOW_GAP = 0.5f;
        private const float FRAME = 1f / 60f;

        private readonly RunKeys _forwardPressed = new RunKeys(isMoveHeld: true, pressedMoveKey: MoveKey.Forward, isRunHeld: false, isActionPressed: false);
        private readonly RunKeys _forwardHeld = new RunKeys(isMoveHeld: true, pressedMoveKey: MoveKey.None, isRunHeld: false, isActionPressed: false);
        private readonly RunKeys _released = new RunKeys(isMoveHeld: false, pressedMoveKey: MoveKey.None, isRunHeld: false, isActionPressed: false);
        private readonly RunKeys _runKeyWithForward = new RunKeys(isMoveHeld: true, pressedMoveKey: MoveKey.None, isRunHeld: true, isActionPressed: false);
        private readonly RunKeys _runKeyAlone = new RunKeys(isMoveHeld: false, pressedMoveKey: MoveKey.None, isRunHeld: true, isActionPressed: false);
        private readonly RunKeys _backPressed = new RunKeys(isMoveHeld: true, pressedMoveKey: MoveKey.Back, isRunHeld: false, isActionPressed: false);
        private readonly RunKeys _attackWhileForward = new RunKeys(isMoveHeld: true, pressedMoveKey: MoveKey.None, isRunHeld: false, isActionPressed: true);

        [Test]
        public void QuickDoubleTapOfForward_StartsTheRun()
        {
            RunLatch latch = DoubleTapped(_forwardPressed, QUICK_GAP);

            Assert.That(latch.IsOn, Is.True);
        }

        [Test]
        public void SlowDoubleTapOfForward_Walks()
        {
            RunLatch latch = DoubleTapped(_forwardPressed, SLOW_GAP);

            Assert.That(latch.IsOn, Is.False);
        }

        [Test]
        public void RunStartedByDoubleTap_LastsWhileAMoveKeyIsHeld()
        {
            RunLatch latch = DoubleTapped(_forwardPressed, QUICK_GAP);
            latch.Update(_forwardHeld, QUICK_GAP + FRAME, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.True);
        }

        [Test]
        public void ReleasingEveryMoveKey_EndsTheRun()
        {
            RunLatch latch = DoubleTapped(_forwardPressed, QUICK_GAP);
            latch.Update(_released, QUICK_GAP + FRAME, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.False);
        }

        [Test]
        public void QuickDoubleTapOfBack_StartsTheRun()
        {
            RunLatch latch = DoubleTapped(_backPressed, QUICK_GAP);

            Assert.That(latch.IsOn, Is.True);
        }

        [Test]
        public void ForwardThenBackQuickly_IsNotADoubleTap()
        {
            RunLatch latch = new RunLatch();
            latch.Update(_forwardPressed, 0f, DOUBLE_TAP_SECONDS);
            latch.Update(_released, FRAME, DOUBLE_TAP_SECONDS);
            latch.Update(_backPressed, QUICK_GAP, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.False);
        }

        [Test]
        public void SwitchingFromForwardToBackWhileRunning_KeepsTheRun()
        {
            RunLatch latch = DoubleTapped(_forwardPressed, QUICK_GAP);
            latch.Update(_backPressed, QUICK_GAP + FRAME, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.True);
        }

        [Test]
        public void RunKeyWithForward_StartsTheRun()
        {
            RunLatch latch = new RunLatch();
            latch.Update(_runKeyWithForward, 0f, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.True);
        }

        [Test]
        public void RunKeyWithoutMoving_DoesNotStartTheRun()
        {
            RunLatch latch = new RunLatch();
            latch.Update(_runKeyAlone, 0f, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.False);
        }

        [Test]
        public void AttackWhileRunning_EndsTheRunUntilItIsStartedAgain()
        {
            RunLatch latch = DoubleTapped(_forwardPressed, QUICK_GAP);
            latch.Update(_attackWhileForward, QUICK_GAP + FRAME, DOUBLE_TAP_SECONDS);
            latch.Update(_forwardHeld, QUICK_GAP + FRAME * 2f, DOUBLE_TAP_SECONDS);

            Assert.That(latch.IsOn, Is.False);
        }

        private RunLatch DoubleTapped(RunKeys pressed, float gap)
        {
            RunLatch latch = new RunLatch();
            latch.Update(pressed, 0f, DOUBLE_TAP_SECONDS);
            latch.Update(_released, FRAME, DOUBLE_TAP_SECONDS);
            latch.Update(pressed, gap, DOUBLE_TAP_SECONDS);

            return latch;
        }
    }
}

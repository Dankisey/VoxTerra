namespace _Project.Code.Client.Features.Input
{
    // The simulation decides which directions may run; the latch only remembers that the player asked to run.
    public sealed class RunLatch
    {
        private MoveKey _lastPressedKey = MoveKey.None;
        private float _lastPressTime = float.NegativeInfinity;

        public bool IsOn { get; private set; }

        public void Update(in RunKeys keys, float time, float doubleTapSeconds)
        {
            bool isMoveKeyPressed = keys.PressedMoveKey != MoveKey.None;

            if (isMoveKeyPressed)
            {
                bool isSameKey = keys.PressedMoveKey == _lastPressedKey;
                bool isDoubleTap = isSameKey && time - _lastPressTime <= doubleTapSeconds;
                _lastPressedKey = keys.PressedMoveKey;
                _lastPressTime = time;

                if (isDoubleTap)
                    IsOn = true;
            }

            bool isRunKeyStartingRun = keys.IsRunHeld && keys.IsMoveHeld;

            if (isRunKeyStartingRun)
                IsOn = true;

            bool isStopped = keys.IsMoveHeld == false || keys.IsActionPressed;

            if (isStopped)
                IsOn = false;
        }
    }
}

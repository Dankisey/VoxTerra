namespace _Project.Code.Client.Features.Input
{
    public readonly struct RunKeys
    {
        public RunKeys(bool isMoveHeld, MoveKey pressedMoveKey, bool isRunHeld, bool isActionPressed)
        {
            IsMoveHeld = isMoveHeld;
            PressedMoveKey = pressedMoveKey;
            IsRunHeld = isRunHeld;
            IsActionPressed = isActionPressed;
        }

        public bool IsMoveHeld { get; }
        public MoveKey PressedMoveKey { get; }
        public bool IsRunHeld { get; }
        public bool IsActionPressed { get; }
    }
}

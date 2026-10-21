namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public struct GlideState
    {
        public bool IsOpen;

        public bool HasReleasedJump;

        public byte JumpHeldTicks;

        public bool IsJumpLocked;

        public bool IsStalled;

        public float Pitch;

        public float Bank;

        public float Speed;

        public float Lift;
    }
}

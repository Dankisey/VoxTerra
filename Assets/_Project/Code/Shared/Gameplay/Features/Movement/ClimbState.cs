using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public enum ClimbMode : byte
    {
        None = 0,
        Climbing = 1,

        Mantling = 2,

        WrappingCorner = 3,

        PassingOverhang = 4,

        Slipping = 5
    }

    public enum ClimbWallSide : byte
    {
        None = 0,
        PositiveX = 1,
        NegativeX = 2,
        PositiveZ = 3,
        NegativeZ = 4
    }

    public struct ClimbState
    {
        public ClimbMode Mode;
        public ClimbWallSide Wall;

        public ClimbWallSide FromWall;

        public bool HasReleasedJump;

        public uint GrabBlockedUntilTick;

        public float TransitionProgress;

        public float3 TransitionFrom;

        public float3 TransitionVia;

        public float3 TransitionTo;
    }
}

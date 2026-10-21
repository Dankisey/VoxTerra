using System;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct PathAgent : IEquatable<PathAgent>
    {

        private const float HEIGHT_TOLERANCE = 0.001f;

        public float Radius;

        public float Height;

        public int StepBlocks;

        public int FallBlocks;

        public int JumpBlocks;

        public int ClimbBlocks;

        public int JumpUpBlocks;

        public bool CanSwim;

        public PathCosts Costs;

        public int Width => math.max(1, (int)math.ceil(2f * (Radius - MovementConstants.COLLISION_EPSILON)));

        public bool CanJump => JumpBlocks >= 2;

        public bool CanClimb => ClimbBlocks > StepBlocks;

        public bool CanJumpUp => JumpUpBlocks > StepBlocks;

        public int HighestRise => math.max(StepBlocks, math.max(CanClimb ? ClimbBlocks : 0, CanJumpUp ? JumpUpBlocks : 0));

        public bool Equals(PathAgent other)
        {
            return Radius == other.Radius
                && Height == other.Height
                && StepBlocks == other.StepBlocks
                && FallBlocks == other.FallBlocks
                && JumpBlocks == other.JumpBlocks
                && ClimbBlocks == other.ClimbBlocks
                && JumpUpBlocks == other.JumpUpBlocks
                && CanSwim == other.CanSwim
                && Costs.Equals(other.Costs);
        }

        public static int BlocksOf(float height)
        {
            return (int)math.floor(height + HEIGHT_TOLERANCE);
        }
    }
}

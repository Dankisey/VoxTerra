using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct PathGraphLink
    {
        public int3 To;

        public PathGraphMove Move;

        public byte Blocks;

        public byte MaxWidth;

        public byte MaxHeight;

        public float Cost;

        public bool CanBeUsedBy(PathAgent agent, int heightBlocks)
        {
            bool fitsBody = agent.Width <= MaxWidth && heightBlocks <= MaxHeight;

            if (fitsBody == false)
                return false;

            switch (Move)
            {
                case PathGraphMove.Walk:
                    return true;

                case PathGraphMove.Fall:
                    return Blocks <= agent.FallBlocks;

                case PathGraphMove.Rise:
                    return Blocks <= agent.HighestRise;

                default:
                    return agent.CanJump && Blocks <= agent.JumpBlocks;
            }
        }
    }

    public enum PathGraphMove : byte
    {

        Walk = 0,

        Fall = 1,

        Rise = 2,

        Jump = 3
    }
}

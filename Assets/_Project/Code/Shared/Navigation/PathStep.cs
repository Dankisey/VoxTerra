using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public struct PathStep
    {
        public int3 To;

        public PathMove Move;

        public float Cost;
    }
}

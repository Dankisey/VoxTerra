using _Project.Code.Shared.Navigation;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{
    [Game]
    public sealed class PathAgentComponent : IComponent
    {
        public PathAgent Value;
    }

    [Game]
    public sealed class FindPathSelfRequestComponent : IComponent
    {
        public float3 Goal;
        public uint RequestedAtTick;
    }

    [Game]
    public sealed class PathComponent : IComponent
    {
        public PathWaypoint[] Waypoints;
        public float3 Goal;
        public bool ReachesGoal;
        public PathFailure Failure;
        public int VisitedNodes;
        public uint FoundAtTick;
    }
}

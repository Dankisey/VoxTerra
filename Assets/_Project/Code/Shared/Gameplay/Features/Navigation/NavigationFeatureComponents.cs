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

    /// <remarks>
    /// Кто просит, не заменяет ждущий запрос новым каждый тик: тик запроса сдвинулся бы, и запрос
    /// ждал бы вечно.
    /// </remarks>
    [Game]
    public sealed class FindPathSelfRequestComponent : IComponent
    {
        public float3 Goal;
        public uint RequestedAtTick;
    }

    /// <remarks>Не дойдя до цели, путь ведёт к ближайшей к ней клетке; почему не дошёл — <see cref="Failure"/>.</remarks>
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

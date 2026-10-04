using _Project.Code.Shared.Navigation;
using Entitas;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Navigation
{
    /// <summary>Габариты и правила, по которым для тела ищется путь.</summary>
    [Game]
    public sealed class PathAgentComponent : IComponent
    {
        public PathAgent Value;
    }

    /// <summary>Найти путь от ступней тела до цели.</summary>
    /// <remarks>
    /// Поиски дороги, и сервер выполняет их по нескольку за тик; остальные ждут, старшие первыми.
    /// Кто просит, не заменяет ждущий запрос новым каждый тик: тик запроса сдвинулся бы, и запрос
    /// ждал бы вечно.
    /// </remarks>
    [Game]
    public sealed class FindPathSelfRequestComponent : IComponent
    {
        public float3 Goal;
        public uint RequestedAtTick;
    }

    /// <summary>Последний найденный путь тела.</summary>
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

using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Итог поиска в managed-виде: клетки пути, способ попасть в каждую, сглаженные точки и отладка.</summary>
    /// <remarks>
    /// Не дойдя до цели, поиск всё равно отдаёт путь — до просмотренной клетки, ближайшей к цели:
    /// существо подойдёт к подножию скалы, а не встанет на месте. Экземпляр переиспользуется между поисками.
    /// </remarks>
    public sealed class PathSearchResult
    {
        public List<int3> Cells { get; } = new List<int3>();

        /// <summary>Как тело попадает в клетку с тем же номером; у первой клетки — <see cref="PathMove.Walk"/>.</summary>
        public List<PathMove> Moves { get; } = new List<PathMove>();

        /// <summary>Путь после сглаживания: точки ступней и способ хода к каждой.</summary>
        public List<PathWaypoint> Waypoints { get; } = new List<PathWaypoint>();

        /// <summary>Просмотренные клетки по порядку; заполняется, только если запрос это просил.</summary>
        public List<int3> VisitedCells { get; } = new List<int3>();

        public bool ReachesGoal { get; internal set; }

        public PathFailure Failure { get; internal set; }

        public int VisitedNodes { get; internal set; }

        /// <summary>Путь вышел на след вожака и дальше идёт по нему.</summary>
        public bool JoinsTrail { get; internal set; }

        /// <summary>Что ответил граф связности.</summary>
        public PathGraphAnswer GraphAnswer { get; internal set; }

        /// <summary>Сколько областей просмотрел поиск по графу.</summary>
        public int VisitedRegions { get; internal set; }

        internal void Clear()
        {
            Cells.Clear();
            Moves.Clear();
            Waypoints.Clear();
            VisitedCells.Clear();
            ReachesGoal = false;
            Failure = PathFailure.None;
            VisitedNodes = 0;
            JoinsTrail = false;
            GraphAnswer = PathGraphAnswer.Unknown;
            VisitedRegions = 0;
        }
    }
}

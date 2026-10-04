using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Итог поиска: клетки пути, способ попасть в каждую и отладочные сведения.</summary>
    /// <remarks>
    /// Не дойдя до цели, поиск всё равно отдаёт путь — до просмотренной клетки, ближайшей к цели:
    /// существо подойдёт к подножию скалы, а не встанет на месте. Экземпляр переиспользуется между поисками.
    /// </remarks>
    public sealed class PathSearchResult
    {
        public List<int3> Cells { get; } = new List<int3>();

        /// <summary>Как тело попадает в клетку с тем же номером; у первой клетки — <see cref="PathMove.Walk"/>.</summary>
        public List<PathMove> Moves { get; } = new List<PathMove>();

        /// <summary>Просмотренные клетки по порядку; заполняется, только если запрос это просил.</summary>
        public List<int3> VisitedCells { get; } = new List<int3>();

        public bool ReachesGoal { get; internal set; }

        public PathFailure Failure { get; internal set; }

        public int VisitedNodes { get; internal set; }

        internal void Clear()
        {
            Cells.Clear();
            Moves.Clear();
            VisitedCells.Clear();
            ReachesGoal = false;
            Failure = PathFailure.None;
            VisitedNodes = 0;
        }
    }
}

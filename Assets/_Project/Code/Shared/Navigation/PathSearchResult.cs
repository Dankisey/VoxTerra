using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public sealed class PathSearchResult
    {
        public List<int3> Cells { get; } = new List<int3>();

        public List<PathMove> Moves { get; } = new List<PathMove>();

        public List<PathWaypoint> Waypoints { get; } = new List<PathWaypoint>();

        public List<int3> VisitedCells { get; } = new List<int3>();

        public bool ReachesGoal { get; internal set; }

        public PathFailure Failure { get; internal set; }

        public int VisitedNodes { get; internal set; }

        public bool JoinsTrail { get; internal set; }

        public PathGraphAnswer GraphAnswer { get; internal set; }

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

namespace _Project.Code.Shared.Navigation
{

    public struct PathSearchSummary
    {
        public bool ReachesGoal;

        public PathFailure Failure;

        public int VisitedNodes;

        public bool JoinsTrail;

        public PathGraphAnswer GraphAnswer;

        public int VisitedRegions;
    }
}

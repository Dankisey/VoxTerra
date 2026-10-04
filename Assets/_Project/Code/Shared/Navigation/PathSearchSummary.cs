namespace _Project.Code.Shared.Navigation
{
    /// <summary>Итог поиска одним числом: дошёл ли, почему нет и сколько клеток просмотрел.</summary>
    public struct PathSearchSummary
    {
        public bool ReachesGoal;

        public PathFailure Failure;

        public int VisitedNodes;

        /// <summary>Путь вышел на след вожака и дальше идёт по нему.</summary>
        public bool JoinsTrail;

        /// <summary>Что ответил граф связности.</summary>
        public PathGraphAnswer GraphAnswer;

        /// <summary>Сколько областей просмотрел поиск по графу.</summary>
        public int VisitedRegions;
    }
}

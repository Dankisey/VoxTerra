using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{

    public interface IPathSearchRules
    {

        PathFailure FailureWhenNothingLeft { get; }

        bool TrySpendVisit();

        bool TryEndEarly(ref PathSearchCore core, int nodeIndex, ref PathSearchSummary summary);

        void FindSteps(int3 cell, NativeList<PathStep> steps);

        bool IsCloser(in PathSearchNode candidate, in PathSearchNode closest, in PathSearchSummary summary);
    }
}

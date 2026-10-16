using Unity.Collections;
using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Что в поиске A* зависит от способа передвижения: соседи, бюджет, ранний конец и ближайшая к цели клетка.</summary>
    /// <remarks>
    /// Реализуют только структуры: <see cref="PathSearchCore"/> обобщён по правилам, и Burst собирает поиск
    /// под каждый способ отдельно, без виртуальных вызовов.
    /// </remarks>
    public interface IPathSearchRules
    {
        /// <summary>Как кончается поиск, перебравший все достижимые клетки.</summary>
        PathFailure FailureWhenNothingLeft { get; }

        /// <summary>Списывает просмотр клетки со своего бюджета; false — бюджет кончился.</summary>
        bool TrySpendVisit();

        /// <summary>Кончает поиск на клетке раньше цели и сам дописывает путь; false — поиск идёт дальше.</summary>
        bool TryEndEarly(ref PathSearchCore core, int nodeIndex, ref PathSearchSummary summary);

        void FindSteps(int3 cell, NativeList<PathStep> steps);

        /// <summary>Ближе ли клетка к цели, чем лучшая прежде: к ней поведёт путь, если цели не достать.</summary>
        bool IsCloser(in PathSearchNode candidate, in PathSearchNode closest, in PathSearchSummary summary);
    }
}

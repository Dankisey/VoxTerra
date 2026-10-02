using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Net
{
    /// <summary>Компоненты своего персонажа, которые ведёт предсказание: репликатор их у владельца не трогает.</summary>
    /// <remarks>
    /// Серверное значение приходит с опозданием на полпинга и легло бы поверх предсказанного —
    /// персонажа дёргало бы до следующей сверки. Состав выводится из записи шага, а не перечисляется.
    /// </remarks>
    public static class OwnerPredictedComponents
    {
        private static readonly Lazy<int[]> _indices = new Lazy<int[]>(PlayerEntityStateCopier.WrittenComponentIndices);

        public static IReadOnlyCollection<int> Indices => _indices.Value;
    }
}

using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Net.Prediction
{
    public static class OwnerPredictedComponents
    {
        private static readonly Lazy<int[]> _indices = new Lazy<int[]>(PlayerEntityStateCopier.WrittenComponentIndices);

        public static IReadOnlyList<int> Indices => _indices.Value;
    }
}

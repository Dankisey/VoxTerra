using System;
using System.Collections.Generic;

namespace _Project.Code.Shared.Net.Prediction
{
    public sealed class OwnerPredictedComponents
    {
        private readonly Lazy<int[]> _indices;

        public OwnerPredictedComponents(PlayerEntityStateCopier playerEntityStateCopierDependency)
        {
            _indices = new Lazy<int[]>(playerEntityStateCopierDependency.WrittenComponentIndices);
        }

        public IReadOnlyList<int> Indices => _indices.Value;
    }
}

using System;
using System.Collections.Generic;
using _Project.Code.Shared.Diagnostics;
using Unity.Profiling;

namespace _Project.Code.Shared.EntitasCore
{
    /// <summary>Владелец корневой фичи и единственная точка, из которой шагает симуляция.</summary>
    /// <remarks>Список фич приходит снаружи: полный набор знает только сборка композиции.</remarks>
    public sealed class ECSRunner
    {
        private static readonly ProfilerMarker TickMarker = new("Simulation.Tick");

        private readonly Feature _root = new("Game");
        private readonly SmoothedDuration _tickDuration = new();

        public bool IsInitialized { get; private set; }

        /// <summary>Ноль на процессе, который симуляцию не шагает.</summary>
        public double TickMilliseconds => _tickDuration.Milliseconds;

        public void Initialize(IEnumerable<Feature> features)
        {
            if (IsInitialized)
                throw new InvalidOperationException($"{nameof(ECSRunner)} уже инициализирован.");

            foreach (Feature feature in features)
                _root.Add(feature);

            _root.Initialize();
            IsInitialized = true;
        }

        /// <summary>Все системы, затем очистка однотиковых компонентов. Строго с частотой <see cref="SimulationTime"/>.</summary>
        public void Tick()
        {
            if (IsInitialized == false)
                return;

            _tickDuration.Begin();

            using (TickMarker.Auto())
            {
                _root.Execute();
                _root.Cleanup();
            }

            _tickDuration.End();
        }

        public void TearDown()
        {
            if (IsInitialized == false)
                return;

            _root.TearDown();
            IsInitialized = false;
        }
    }
}

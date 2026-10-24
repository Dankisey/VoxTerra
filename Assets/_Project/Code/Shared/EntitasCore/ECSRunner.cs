using System;
using System.Collections.Generic;
using _Project.Code.Shared.Diagnostics;
using Unity.Profiling;

namespace _Project.Code.Shared.EntitasCore
{
    public sealed class ECSRunner
    {
        private static readonly ProfilerMarker _tickMarker = new("Simulation.Tick");

        private readonly Feature _root = new("Game");
        private readonly SmoothedDuration _tickDuration = new();

        public bool IsInitialized { get; private set; }

        public double TickMilliseconds => _tickDuration.Milliseconds;

        public void Initialize(IEnumerable<Feature> features)
        {
            if (IsInitialized)
                throw new InvalidOperationException($"{nameof(ECSRunner)} is already initialized.");

            foreach (Feature feature in features)
                _root.Add(feature);

            _root.Initialize();
            IsInitialized = true;
        }

        public void Tick()
        {
            if (IsInitialized == false)
                return;

            _tickDuration.Begin();

            using (_tickMarker.Auto())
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

using System;
using System.Collections.Generic;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Infrastructure
{
    public sealed class SimulationTestHost : IDisposable
    {
        private readonly DiContainer _container = new _Project.Code.Editor.Content.AuthoringComposition().Container;
        private readonly Feature _root = new Feature("Simulation Test");
        private readonly List<Feature> _features = new List<Feature>();

        public SimulationTestHost(Contexts contexts)
        {
            _container.Bind<Contexts>().FromInstance(contexts).AsSingle();
            _container.Bind<SystemsFactory>().AsSingle();
            _container.Bind<SimulationFeatureOrder>().AsSingle();
        }

        public Feature Root => _root;

        private SimulationFeatureOrder FeatureOrder => _container.Resolve<SimulationFeatureOrder>();

        public SimulationTestHost With<TDependency>(TDependency dependency)
        {
            _container.Bind<TDependency>().FromInstance(dependency).AsSingle();

            return this;
        }

        public void StartAll()
        {
            Start(FeatureOrder.CreateAll());
        }

        public void StartOnly(params Type[] featureTypes)
        {
            Start(FeatureOrder.CreateOnly(featureTypes));
        }

        public void StartWithout(params Type[] featureTypes)
        {
            Start(FeatureOrder.CreateWithout(featureTypes));
        }

        public void RunTick()
        {
            _root.Execute();
            _root.Cleanup();
        }

        public void Dispose()
        {
            bool isStarted = _features.Count > 0;

            if (isStarted)
                _root.TearDown();

            Object.DestroyImmediate(_root.gameObject);

            foreach (Feature feature in _features)
            {
                bool isLeftInScene = feature.gameObject != null;

                if (isLeftInScene)
                    Object.DestroyImmediate(feature.gameObject);
            }
        }

        private void Start(List<Feature> features)
        {
            if (_features.Count > 0)
                throw new InvalidOperationException("Tick is already assembled.");

            foreach (Feature feature in features)
            {
                _root.Add(feature);
                _features.Add(feature);
            }

            _root.Initialize();
        }
    }
}

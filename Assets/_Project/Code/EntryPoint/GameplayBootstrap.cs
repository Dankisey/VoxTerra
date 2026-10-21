using System;
using System.Collections.Generic;
using _Project.Code.Server.Net;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features;
using Zenject;

namespace _Project.Code.EntryPoint
{
    public sealed class GameplayBootstrap : IInitializable, IDisposable
    {
        private readonly ECSRunner _runner;
        private readonly SystemsFactory _systems;
        private readonly SimulationFeatureOrder _featureOrder;

        public GameplayBootstrap(ECSRunner runner, SystemsFactory systems, SimulationFeatureOrder featureOrder)
        {
            _runner = runner;
            _systems = systems;
            _featureOrder = featureOrder;
        }

        public void Initialize()
        {
            _runner.Initialize(CreateFeatures());
        }

        public void Dispose()
        {
            _runner.TearDown();
        }

        private IEnumerable<Feature> CreateFeatures()
        {
            List<Feature> features = _featureOrder.CreateAll();
            features.Add(_systems.Get<NetworkSyncFeature>());

            return features;
        }
    }
}

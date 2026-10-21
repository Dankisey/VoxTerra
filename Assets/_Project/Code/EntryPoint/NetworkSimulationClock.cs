using System;
using _Project.Code.Shared.EntitasCore;
using FishNet.Managing;
using FishNet.Managing.Timing;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.EntryPoint
{
    // Run after FishNet applies predicted movement.
    public sealed class NetworkSimulationClock : ISimulationClock, IInitializable, IDisposable
    {
        private readonly ECSRunner _runner;
        private readonly NetworkManager _network;

        private TimeManager _time;

        public NetworkSimulationClock(ECSRunner runner, NetworkManager network)
        {
            _runner = runner;
            _network = network;
        }

        public uint Tick => _time == null ? 0u : _time.Tick;

        public float Alpha => _time == null ? 0f : math.saturate((float)_time.GetTickPercentAsDouble());

        public void Initialize()
        {
            _time = _network.TimeManager;
            _time.SetTickRate(SimulationTime.TICK_RATE);
            _time.OnPostTick += OnPostTick;
        }

        public void Dispose()
        {
            if (_time != null)
                _time.OnPostTick -= OnPostTick;
        }

        private void OnPostTick()
        {
            if (_network.IsServerStarted)
                _runner.Tick();
        }
    }
}

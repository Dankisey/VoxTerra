using System;
using _Project.Code.Shared.EntitasCore;
using FishNet.Managing;
using FishNet.Managing.Timing;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>Тик симуляции ведёт <c>TimeManager</c> FishNet, чтобы клиент нумеровал тики так же, как сервер.</summary>
    /// <remarks>
    /// Шагает только сервер. Шаг на <c>OnPostTick</c>: на <c>OnTick</c> реплицируемые вызовы двигают
    /// предсказываемых персонажей, и системам нужны уже новые позиции. Частоту задаёт константа
    /// <see cref="SimulationTime.TICK_RATE"/>, а не компонент: <c>Shared</c> не знает про сеть.
    /// </remarks>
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

        /// <remarks><c>Tick</c>, а не <c>LocalTick</c>: локальный счётчик у каждой машины свой.</remarks>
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

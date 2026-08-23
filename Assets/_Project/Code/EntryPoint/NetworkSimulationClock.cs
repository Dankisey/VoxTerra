using System;
using _Project.Code.Shared.EntitasCore;
using FishNet.Managing;
using FishNet.Managing.Timing;
using Unity.Mathematics;
using Zenject;

namespace _Project.Code.EntryPoint
{
    /// <summary>
    /// Источник тика симуляции: шаг делает <c>TimeManager</c> из FishNet, а не собственный аккумулятор.
    /// </summary>
    /// <remarks>
    /// Тик ведёт сеть, потому что в вехе M5 клиент начнёт переигрывать прошлые тики и обязан
    /// нумеровать их так же, как сервер. Свой таймер такой общей нумерации не даёт.
    ///
    /// Шагает симуляцию только сервер (инвариант 1): на чистом клиенте обработчик тика
    /// не делает ничего, а состояние приезжает от сервера.
    ///
    /// Частоту тика задаёт <see cref="SimulationTime.TICK_RATE"/>, и она же выставляется
    /// в <c>TimeManager</c> при старте. Направление здесь именно такое, а не обратное:
    /// шаг времени нужен системам симуляции константой времени компиляции и должен быть
    /// одинаков у сервера, клиента и edit-mode тестов, а <c>_Project.Shared</c> не имеет
    /// права знать про сеть (инвариант 5). Значение всё равно одно на весь проект —
    /// просто источником служит константа, а настройка компонента ей подчиняется.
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

        public float Alpha => _time == null ? 0f : math.saturate((float)_time.GetTickPercentAsDouble());

        public void Initialize()
        {
            _time = _network.TimeManager;
            _time.SetTickRate(SimulationTime.TICK_RATE);
            _time.OnTick += OnTick;
        }

        public void Dispose()
        {
            if (_time == null)
                return;

            _time.OnTick -= OnTick;
        }

        private void OnTick()
        {
            if (_network.IsServerStarted == false)
                return;

            _runner.Tick();
        }
    }
}

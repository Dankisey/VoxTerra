using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Каждый тик снимает намерение игрока и отправляет его серверу.
    /// </summary>
    /// <remarks>
    /// Живёт вне Entitas сознательно: симуляция крутится только на сервере (инвариант 1),
    /// на клиенте систем не тикает никто, а ввод собирать всё равно надо. Тик берётся у
    /// <c>TimeManager</c>, чтобы у команды был тот же номер тика, что и у сервера.
    ///
    /// История ввода пишется здесь же и пока никем не читается: она понадобится
    /// предсказанию в вехе M5, когда клиент начнёт переигрывать прошлые тики.
    /// </remarks>
    public sealed class LocalInputSender : IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly IInputSource _inputSource;
        private readonly InputHistory _history;

        private PlayerNetworkBridge _bridge;

        public LocalInputSender(NetworkManager network, IInputSource inputSource, InputHistory history)
        {
            _network = network;
            _inputSource = inputSource;
            _history = history;
        }

        public void Initialize()
        {
            _network.TimeManager.OnTick += OnTick;
        }

        public void Dispose()
        {
            _network.TimeManager.OnTick -= OnTick;
        }

        private void OnTick()
        {
            if (_bridge == null && OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return;

            InputCommand command = _inputSource.ReadCommand((int)_network.TimeManager.LocalTick);

            _history.Add(command);
            _bridge.SendInput(command);
        }
    }
}

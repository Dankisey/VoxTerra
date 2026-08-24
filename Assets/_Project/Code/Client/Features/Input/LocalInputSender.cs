using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <summary>
    /// Отдаёт мосту собственного персонажа намерение игрока и попутно ведёт историю ввода.
    /// </summary>
    /// <remarks>
    /// Раньше этот класс сам отправлял команду серверу вызовом RPC. С приходом предсказания
    /// отправкой занимается FishNet: команда едет вместе с реплицируемым вызовом, чтобы
    /// сервер выполнил ровно тот же шаг, что клиент уже выполнил у себя. Поэтому здесь
    /// остались две вещи — подсунуть мосту источник ввода и записать историю.
    ///
    /// Мост забирает команду сам, в нужный момент тика. Так снимается зависимость от порядка
    /// подписки на <c>OnTick</c>: перепутанный порядок дал бы ввод, опоздавший на тик, — то
    /// есть ровно ту задержку управления, которую предсказание и должно убирать.
    ///
    /// История пока никем не читается: переигрыванием тиков занимается FishNet, у которого
    /// своя очередь команд. Она остаётся заделом под отладку расхождений и под серверное
    /// сглаживание джиттера.
    /// </remarks>
    public sealed class LocalInputSender : IPlayerInputSource, IInitializable, IDisposable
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

        public InputCommand ReadCommand(uint tick)
        {
            InputCommand command = _inputSource.ReadCommand(tick);

            _history.Add(command);

            return command;
        }

        /// <remarks>
        /// Ищет свой объект каждый тик, пока не найдёт: сервер создаёт его не в момент
        /// подключения, а когда доедет спавн. Найдя, только отдаёт себя мосту — дальше
        /// инициатива у моста.
        /// </remarks>
        private void OnTick()
        {
            if (_bridge != null)
                return;

            if (OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return;

            _bridge.SetInputSource(this);
        }
    }
}

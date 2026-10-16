using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Input;
using FishNet.Managing;
using Zenject;

namespace _Project.Code.Client.Features.Input
{
    /// <remarks>
    /// Отправляет команду FishNet вместе с предсказанием, поэтому здесь только передача
    /// источника мосту. Мост забирает команду сам — так ввод не опаздывает на тик из-за
    /// порядка подписки на <c>OnTick</c>.
    /// </remarks>
    public sealed class LocalInputSender : IPlayerInputSource, IInitializable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly IInputSource _inputSource;

        private PlayerNetworkBridge _bridge;

        public LocalInputSender(NetworkManager network, IInputSource inputSource)
        {
            _network = network;
            _inputSource = inputSource;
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
            return _inputSource.ReadCommand(tick);
        }

        private void OnTick()
        {
            bool isBridgeFound = _bridge != null;

            if (isBridgeFound || OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return;

            _bridge.SetInputSource(this);
        }
    }
}

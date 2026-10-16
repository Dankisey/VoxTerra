using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Net.Bridges;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.Crosshair
{
    /// <remarks>
    /// Прицел виден только в боевом режиме: в свободном камера висит за спиной, и центр экрана
    /// не означает ничего. И только пока можно действовать: на стене и в прерывании стрелять нечем.
    /// Режим и разрешение спрашиваются у моста — правило обязано совпадать с отображением персонажа.
    /// </remarks>
    public sealed class Crosshair : IInitializable, IDisposable, ITickable
    {
        private const string OBJECT_NAME = "Crosshair";

        private readonly NetworkManager _network;

        private CrosshairView _view;
        private PlayerNetworkBridge _bridge;

        public Crosshair(NetworkManager network)
        {
            _network = network;
        }

        public void Initialize()
        {
            _view = CrosshairView.Create(OBJECT_NAME);
        }

        public void Dispose()
        {
            if (_view == null)
                return;

            Object.Destroy(_view.gameObject);
            _view = null;
        }

        public void Tick()
        {
            if (_view != null)
                _view.IsVisible = IsOwnerReadyToAim();
        }

        private bool IsOwnerReadyToAim()
        {
            bool hasClock = _network != null && _network.TimeManager != null;
            bool hasBridge = hasClock && (_bridge != null || OwnedNetworkObjects.TryFind(_network, out _bridge));

            return hasBridge && _bridge.IsInCombatMode(_network.TimeManager.Tick) && _bridge.CanPerformCombatActions;
        }
    }
}

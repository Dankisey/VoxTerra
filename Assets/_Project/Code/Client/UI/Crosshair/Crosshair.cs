using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Net;
using FishNet.Managing;
using UnityEngine;
using Zenject;

namespace _Project.Code.Client.UI.Crosshair
{
    /// <summary>Заводит прицел на время сессии и показывает его только в боевом режиме.</summary>
    /// <remarks>
    /// <b>Прицел нужен там, где им целятся.</b> В свободном режиме камера висит за спиной,
    /// и центр экрана не означает ничего: крест там сбивал бы с толку, показывая точку,
    /// в которую игрок ничего не отправляет. В боевом режиме камера смотрит вдоль луча
    /// прицеливания, и центр экрана — это ровно он.
    ///
    /// Режим спрашивается у собственного моста, а не считается здесь: у владельца он
    /// предсказан, и правило «как узнать боевой режим» обязано быть общим с отображением
    /// персонажа (см. <c>PlayerNetworkBridge.IsInCombatMode</c>).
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

            UnityEngine.Object.Destroy(_view.gameObject);
            _view = null;
        }

        public void Tick()
        {
            if (_view == null)
                return;

            _view.IsVisible = IsAiming();
        }

        private bool IsAiming()
        {
            if (_network == null || _network.TimeManager == null)
                return false;

            if (_bridge == null && OwnedNetworkObjects.TryFind(_network, out _bridge) == false)
                return false;

            return _bridge != null && _bridge.IsInCombatMode(_network.TimeManager.Tick);
        }
    }
}

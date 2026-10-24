using System;
using _Project.Code.Client.Presentation.Characters;
using FishNet.Managing;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.Crosshair
{
    public sealed class Crosshair : IInitializable, IDisposable, ITickable
    {
        private const string OBJECT_NAME = "Crosshair";

        private readonly NetworkManager _network;
        private readonly PlayerPresentationReader _localPlayer;

        private CrosshairView _view;

        public Crosshair(NetworkManager network, Contexts contexts)
        {
            _network = network;
            _localPlayer = new PlayerPresentationReader(new LocalPlayerEntity(contexts.game), null);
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
            bool isInCombatMode = hasClock && _localPlayer.IsInCombatMode(_network.TimeManager.Tick);

            return isInCombatMode && _localPlayer.CanPerformCombatActions;
        }
    }
}

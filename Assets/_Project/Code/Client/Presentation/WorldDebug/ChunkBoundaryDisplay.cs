#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using _Project.Code.Client.Net;
using _Project.Code.Shared.Net;
using _Project.Code.Shared.World.Chunks;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.WorldDebug
{
    /// <summary>F3+G: границы чанка, в котором находятся ступни своего игрока.</summary>
    /// <remarks>Читает сущность владельца на хосте и её зеркало на отдельном клиенте; симуляцию не меняет.</remarks>
    public sealed class ChunkBoundaryDisplay : IInitializable, ILateTickable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly Material _material;
        private readonly MobCampBoundaries _camps;

        private PlayerNetworkBridge _bridge;
        private ChunkBoundaryView _view;
        private bool _isVisible;

        public ChunkBoundaryDisplay(NetworkManager network, Contexts contexts, Material material)
        {
            _network = network;
            _game = contexts.game;
            _material = material;
            _camps = new MobCampBoundaries(_game, material);
        }

        public void Initialize()
        {
            _view = ChunkBoundaryView.Create(_material);
        }

        public void LateTick()
        {
            if (IsTogglePressed())
                _isVisible = _isVisible == false;

            float3 feet = default;
            bool canShow = _isVisible && TryGetFeet(out feet);

            if (canShow == false)
            {
                _view.Hide();
                _camps.Hide();

                return;
            }

            int3 block = (int3)math.floor(feet);
            int3 chunk = ChunkCoordinates.ToChunk(block);
            _view.Show(chunk);
            _camps.Show();
        }

        public void Dispose()
        {
            if (_view != null)
                Object.Destroy(_view.gameObject);

            _camps.Dispose();
        }

        private bool TryGetFeet(out float3 feet)
        {
            feet = default;
            bool hasBridge = _bridge != null || OwnedNetworkObjects.TryFind(_network, out _bridge);

            if (hasBridge == false)
                return false;

            GameEntity player = _game.GetEntityWithNetworkId(_bridge.NetworkId);
            bool hasPosition = player != null && player.isEnabled && player.hasPosition;

            if (hasPosition == false)
                return false;

            feet = player.position.Value;

            return true;
        }

        private bool IsTogglePressed()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return false;

            bool isGPressedWhileF3Held = keyboard.f3Key.isPressed && keyboard.gKey.wasPressedThisFrame;
            bool isF3PressedWhileGHeld = keyboard.gKey.isPressed && keyboard.f3Key.wasPressedThisFrame;

            return isGPressedWhileF3Held || isF3PressedWhileGHeld;
        }
    }
}
#endif

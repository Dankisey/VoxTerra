#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.World.Chunks;
using FishNet.Managing;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.Presentation.WorldDebug
{
    public sealed class ChunkBoundaryDisplay : IInitializable, ILateTickable, IDisposable
    {
        private readonly NetworkManager _network;
        private readonly GameContext _game;
        private readonly Material _material;
        private readonly MobCampBoundaries _camps;
        private readonly LocalPlayerEntity _localPlayer;

        private ChunkBoundaryView _view;
        private bool _isVisible;
        private readonly ChunkBoundaryViewFactory _chunkBoundaryViewFactory;
        private readonly DesktopKeyBindings _desktopKeyBindings;

        public ChunkBoundaryDisplay(NetworkManager network, Contexts contexts, Material material,
            ChunkBoundaryViewFactory chunkBoundaryViewFactoryDependency,
            DesktopKeyBindings desktopKeyBindingsDependency
        )
        {
            _chunkBoundaryViewFactory = chunkBoundaryViewFactoryDependency;
            _desktopKeyBindings = desktopKeyBindingsDependency;
            _network = network;
            _game = contexts.game;
            _material = material;
            _camps = new MobCampBoundaries(_game, material, chunkBoundaryViewFactoryDependency: _chunkBoundaryViewFactory);
            _localPlayer = new LocalPlayerEntity(_game);
        }

        public void Initialize()
        {
            _view = _chunkBoundaryViewFactory.Create(_material);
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
            int3 chunk = default(ChunkCoordinates).ToChunk(block);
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
            GameEntity player = _localPlayer.Entity;
            bool hasPosition = player != null && player.isEnabled && player.hasPosition;

            if (hasPosition == false)
                return false;

            feet = player.position.Value;

            return true;
        }

        private bool IsTogglePressed()
        {
            return _desktopKeyBindings.IsF3ChordPressed(Keyboard.current, Key.G);
        }
    }
}
#endif

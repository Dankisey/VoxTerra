using System;
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.World;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;
using Object = UnityEngine.Object;

namespace _Project.Code.Client.UI.DebugOverlay
{
    public sealed class WorldDebugOverlay : IInitializable, ITickable, IDisposable
    {
        private const float REFRESH_INTERVAL_SECONDS = 0.25f;
        private const float MILLISECONDS_PER_SECOND = 1000f;
        private const string OBJECT_NAME = "WorldDebugOverlay";
        private const int LINE_COUNT = 11;
        private const int WIDTH = 400;

        private readonly WorstFrameTracker _worstFrame = new();
        private readonly GameContext _game;
        private readonly ECSRunner _runner;
        private readonly WorldService _world;
        private readonly ChunkStore _store;
        private readonly ChunkViewPool _views;
        private readonly WorldSettings _settings;

        private ProfilerRecorder _drawCallsRecorder;
        private ProfilerRecorder _systemMemoryRecorder;
        private ProfilerRecorder _allocationRecorder;
        private DebugOverlayView _view;
        private float _refreshCountdown;
        private bool _wasF3UsedForChord;
        private readonly DebugNumberFormatter _debugNumberFormatter;
        private readonly DebugOverlayFactory _debugOverlayFactory;
        private readonly DesktopKeyBindings _desktopKeyBindings;

        public WorldDebugOverlay(
            Contexts contexts,
            ECSRunner runner,
            WorldService world,
            ChunkStore store,
            ChunkViewPool views,
            WorldSettings settings,
            DebugNumberFormatter debugNumberFormatterDependency,
            DebugOverlayFactory debugOverlayFactoryDependency,
            DesktopKeyBindings desktopKeyBindingsDependency
        )
        {
            _debugNumberFormatter = debugNumberFormatterDependency;
            _debugOverlayFactory = debugOverlayFactoryDependency;
            _desktopKeyBindings = desktopKeyBindingsDependency;
            _game = contexts.game;
            _runner = runner;
            _world = world;
            _store = store;
            _views = views;
            _settings = settings;
        }

        public void Initialize()
        {
            _drawCallsRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _systemMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            _allocationRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _view = _debugOverlayFactory.Create(OBJECT_NAME, LINE_COUNT, WIDTH, DebugOverlayCorner.TopLeft);
        }

        public void Tick()
        {
            _worstFrame.Track(Time.unscaledDeltaTime);
            HandleKeys();

            if (_view.IsVisible == false)
                return;

            _refreshCountdown -= Time.unscaledDeltaTime;

            if (_refreshCountdown > 0f)
                return;

            _refreshCountdown = REFRESH_INTERVAL_SECONDS;
            _view.SetText(BuildText());
        }

        public void Dispose()
        {
            _drawCallsRecorder.Dispose();
            _systemMemoryRecorder.Dispose();
            _allocationRecorder.Dispose();

            if (_view != null)
                Object.Destroy(_view.gameObject);
        }

        private void HandleKeys()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.f3Key.wasPressedThisFrame)
                _wasF3UsedForChord = keyboard.gKey.isPressed || keyboard.bKey.isPressed;

            bool isF3Chord = _desktopKeyBindings.IsF3ChordPressed(keyboard, Key.G)
                || _desktopKeyBindings.IsF3ChordPressed(keyboard, Key.B);

            if (isF3Chord)
                _wasF3UsedForChord = true;

            bool isWorldTogglePressed = keyboard.f3Key.wasReleasedThisFrame && _wasF3UsedForChord == false;

            if (isWorldTogglePressed)
                RefreshAfter(_view.Toggle);
        }

        private void RefreshAfter(Action change)
        {
            change();
            _refreshCountdown = 0f;
        }

        private string BuildText()
        {
            return "World · F3 · borders F3+G · shapes F3+B\n"
                + FrameLine() + "\n"
                + TickLine() + "\n"
                + ChunksLine() + "\n"
                + JobsLine() + "\n"
                + MemoryLine() + "\n"
                + RenderLine() + "\n"
                + CombatLine();
        }

        private string FrameLine()
        {
            float frameSeconds = Time.unscaledDeltaTime;
            string frameMilliseconds = _debugNumberFormatter.OneDecimal(frameSeconds * MILLISECONDS_PER_SECOND);
            string worstMilliseconds = _debugNumberFormatter.OneDecimal(_worstFrame.WorstSeconds * MILLISECONDS_PER_SECOND);
            int framesPerSecond = frameSeconds > 0f ? Mathf.RoundToInt(1f / frameSeconds) : 0;

            return $"{framesPerSecond} fps · frame {frameMilliseconds} ms · worst {worstMilliseconds} ms";
        }

        private string TickLine()
        {
            string simulation = _debugNumberFormatter.Milliseconds(_runner.TickMilliseconds);
            string world = _debugNumberFormatter.Milliseconds(_world.TickMilliseconds);

            return $"tick: sim {simulation} · world {world}";
        }

        private string ChunksLine()
        {
            return $"chunks {_world.ResidentChunkCount} · meshed {_world.MeshedChunkCount} · drawn {_views.ShownCount}\npool {_views.CreatedCount} · view {_settings.VisualRadiusChunks} chunks";
        }

        private string JobsLine()
        {
            int usedSlots = _store.SlotCapacity - _store.FreeSlotCount;

            return $"jobs: gen {_world.GenerationJobCount} · mesh {_world.MeshJobCount}\nstore {usedSlots}/{_store.SlotCapacity} slots";
        }

        private string MemoryLine()
        {
            string voxels = _debugNumberFormatter.Megabytes(_store.VoxelMemoryBytes);
            string meshes = _debugNumberFormatter.Megabytes(_views.MeshMemoryBytes);
            string process = _debugNumberFormatter.Memory(_systemMemoryRecorder);

            return $"memory: voxels {voxels} · mesh {meshes}\nprocess {process}";
        }

        private string RenderLine()
        {
            string drawCalls = _debugNumberFormatter.Count(_drawCallsRecorder);

            return $"draw calls {drawCalls}";
        }

        private string CombatLine()
        {
            int projectileCount = _game.GetGroup(GameMatcher.Projectile).count;
            string allocation = _debugNumberFormatter.CompactBytes(_allocationRecorder);

            return $"projectiles {projectileCount} · alloc/frame {allocation}";
        }
    }
}

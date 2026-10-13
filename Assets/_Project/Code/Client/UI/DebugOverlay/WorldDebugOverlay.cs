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
    /// <summary>
    /// Числа, по которым решается, окупится ли greedy meshing, плюс снаряды и аллокации для приёмки боя.
    /// </summary>
    /// <remarks>
    /// Время тиков меряют сами сервисы, а не <c>ProfilerRecorder</c> по маркеру: рекордер
    /// на невовремя созданный маркер молча отвечает прочерком. <c>sim tick</c> на чистом
    /// клиенте всегда прочерк — симуляцию шагает только сервер.
    /// </remarks>
    public sealed class WorldDebugOverlay : IInitializable, ITickable, IDisposable
    {
        private const float REFRESH_INTERVAL_SECONDS = 0.25f;
        private const float MILLISECONDS_PER_SECOND = 1000f;
        private const string OBJECT_NAME = "WorldDebugOverlay";
        private const int LINE_COUNT = 13;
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
        private ShadowSettingsTuner _shadows;
        private DebugOverlayView _view;
        private float _refreshCountdown;
        private bool _wasF3UsedForChord;

        public WorldDebugOverlay(
            Contexts contexts,
            ECSRunner runner,
            WorldService world,
            ChunkStore store,
            ChunkViewPool views,
            WorldSettings settings
        )
        {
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
            _shadows = new ShadowSettingsTuner();
            _view = DebugOverlayView.Create(OBJECT_NAME, LINE_COUNT, WIDTH, DebugOverlayCorner.TopLeft);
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
            _shadows?.RestoreOriginal();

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

            bool isF3Chord = DesktopKeyBindings.IsF3ChordPressed(keyboard, Key.G)
                || DesktopKeyBindings.IsF3ChordPressed(keyboard, Key.B);

            if (isF3Chord)
                _wasF3UsedForChord = true;

            // Одиночный F3 переключает панель при отпускании; сочетания оставляют её как есть.
            bool isWorldTogglePressed = keyboard.f3Key.wasReleasedThisFrame && _wasF3UsedForChord == false;

            if (isWorldTogglePressed)
                RefreshAfter(_view.Toggle);

            if (keyboard.f4Key.wasPressedThisFrame)
                RefreshAfter(ToggleChunkShadows);

            if (keyboard.f5Key.wasPressedThisFrame)
                RefreshAfter(_shadows.CycleCascades);

            if (keyboard.f6Key.wasPressedThisFrame)
                RefreshAfter(_shadows.CycleDistance);

            if (keyboard.f7Key.wasPressedThisFrame)
                RefreshAfter(_shadows.CycleShadowmapResolution);
        }

        private void RefreshAfter(Action change)
        {
            change();
            _refreshCountdown = 0f;
        }

        private void ToggleChunkShadows()
        {
            _views.SetShadowCasting(_views.IsShadowCastingEnabled == false);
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
                + CombatLine() + "\n"
                + ChunkShadowsLine() + "\n"
                + ShadowMapLine();
        }

        private string FrameLine()
        {
            float frameSeconds = Time.unscaledDeltaTime;
            string frameMilliseconds = DebugNumberFormatter.OneDecimal(frameSeconds * MILLISECONDS_PER_SECOND);
            string worstMilliseconds = DebugNumberFormatter.OneDecimal(_worstFrame.WorstSeconds * MILLISECONDS_PER_SECOND);
            int framesPerSecond = frameSeconds > 0f ? Mathf.RoundToInt(1f / frameSeconds) : 0;

            return $"{framesPerSecond} fps · frame {frameMilliseconds} ms · worst {worstMilliseconds} ms";
        }

        private string TickLine()
        {
            string simulation = DebugNumberFormatter.Milliseconds(_runner.TickMilliseconds);
            string world = DebugNumberFormatter.Milliseconds(_world.TickMilliseconds);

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
            string voxels = DebugNumberFormatter.Megabytes(_store.VoxelMemoryBytes);
            string meshes = DebugNumberFormatter.Megabytes(_views.MeshMemoryBytes);
            string process = DebugNumberFormatter.Memory(_systemMemoryRecorder);

            return $"memory: voxels {voxels} · mesh {meshes}\nprocess {process}";
        }

        private string RenderLine()
        {
            string drawCalls = DebugNumberFormatter.Count(_drawCallsRecorder);

            return $"draw calls {drawCalls}";
        }

        /// <remarks>Снаряды считаются по сущностям симуляции, а не по нарисованным стрелам.</remarks>
        private string CombatLine()
        {
            int projectileCount = _game.GetGroup(GameMatcher.Projectile).count;
            string allocation = DebugNumberFormatter.CompactBytes(_allocationRecorder);

            return $"projectiles {projectileCount} · alloc/frame {allocation}";
        }

        private string ChunkShadowsLine()
        {
            string chunkShadows = _views.IsShadowCastingEnabled ? "on" : "off";
            string cascades = _shadows.IsAvailable ? _shadows.CascadeCount.ToString() : DebugNumberFormatter.NO_VALUE;

            return $"F4 shadows {chunkShadows} · F5 cascades {cascades}";
        }

        private string ShadowMapLine()
        {
            string distance = _shadows.IsAvailable ? DebugNumberFormatter.OneDecimal(_shadows.ShadowDistance) : DebugNumberFormatter.NO_VALUE;
            string resolution = _shadows.IsAvailable ? _shadows.ShadowmapResolution.ToString() : DebugNumberFormatter.NO_VALUE;

            return $"F6 shadows {distance} m · F7 map {resolution}";
        }
    }
}

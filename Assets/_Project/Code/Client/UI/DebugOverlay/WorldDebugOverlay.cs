using System;
using System.Globalization;
using _Project.Code.Client.World;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Zenject;

namespace _Project.Code.Client.UI.DebugOverlay
{
    /// <summary>
    /// Собирает числа, по которым принимается решение о стоимости воксельного мира,
    /// и показывает их поверх картинки. Переключается клавишей F3.
    /// </summary>
    /// <remarks>
    /// Оверлей нужен ровно для одного вопроса: окупится ли greedy meshing. Ответ даёт
    /// не ощущение от игры, а число нарисованных чанков и объём геометрии, поэтому здесь
    /// собраны именно они, а не общий набор «всё, что можно измерить».
    ///
    /// Время шага симуляции и конвейера чанков меряют сами сервисы (<c>SmoothedDuration</c>),
    /// а не <c>ProfilerRecorder</c> по маркеру: рекордер ищет маркер по имени в момент
    /// создания и на невовремя созданный маркер молча отвечает прочерком — ровно это
    /// и случилось в билде, пока в редакторе всё показывалось.
    ///
    /// Через <c>ProfilerRecorder</c> идут только draw calls и память процесса: своего
    /// источника у них нет. В релизном билде рекордер невалиден, и там будет прочерк.
    ///
    /// <c>sim tick</c> на чистом клиенте всегда прочерк, и это правильно: симуляцию
    /// шагает только сервер.
    ///
    /// Снаряды и аллокации живут здесь же, хотя к вокселям отношения не имеют: обе цифры
    /// нужны приёмке боя, а второй оверлей ради двух чисел — это второй набор плумбинга.
    /// Снаряды считаются по группе сущностей, то есть показывают состояние симуляции,
    /// а не число нарисованных стрел.
    ///
    /// Худший кадр за окно показывается отдельно от среднего намеренно. Фризы стриминга
    /// не видны в среднем времени кадра: один кадр на 40 мс среди шестидесяти по 7 мс
    /// сдвигает среднее меньше чем на миллисекунду, а глазом читается как рывок.
    /// </remarks>
    public sealed class WorldDebugOverlay : IInitializable, ITickable, IDisposable
    {
        /// <summary>Как часто пересобирается текст. Каждый кадр не нужно: числа глазами всё равно не читаются быстрее.</summary>
        private const float REFRESH_INTERVAL_SECONDS = 0.25f;

        /// <summary>Окно, по которому ищется худший кадр.</summary>
        private const float WORST_FRAME_WINDOW_SECONDS = 1f;

        private const float MILLISECONDS_PER_SECOND = 1000f;
        private const double NANOSECONDS_PER_MILLISECOND = 1000000d;
        private const float BYTES_PER_MEGABYTE = 1024f * 1024f;
        private const float BYTES_PER_KILOBYTE = 1024f;

        private const string NO_VALUE = "—";

        private const string OBJECT_NAME = "WorldDebugOverlay";
        private const int LINE_COUNT = 9;
        private const int WIDTH = 820;

        /// <remarks>
        /// Числа печатаются в инвариантной культуре, потому что текст оверлея английский:
        /// на русской локали иначе получается «2,1 ms» — половина строки на одном языке,
        /// половина на другом.
        /// </remarks>
        private const string FRAME_FORMAT = "0.0";
        private const string MARKER_FORMAT = "0.00";
        private const string MEGABYTE_FORMAT = "0.0";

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
        private UniversalRenderPipelineAsset _pipeline;
        private int _originalCascadeCount;
        private float _originalShadowDistance;
        private int _originalShadowmapResolution;

        private float _refreshCountdown;
        private float _worstFrameSeconds;
        private float _worstFrameCountdown;
        private float _shownWorstFrameSeconds;

        public WorldDebugOverlay(
            Contexts contexts,
            ECSRunner runner,
            WorldService world,
            ChunkStore store,
            ChunkViewPool views,
            WorldSettings settings)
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

            _view = DebugOverlayView.Create(OBJECT_NAME, LINE_COUNT, WIDTH, DebugOverlayCorner.TopLeft);

            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            if (_pipeline == null)
                return;

            _originalCascadeCount = _pipeline.shadowCascadeCount;
            _originalShadowDistance = _pipeline.shadowDistance;
            _originalShadowmapResolution = _pipeline.mainLightShadowmapResolution;
        }

        public void Tick()
        {
            TrackWorstFrame();
            ToggleOnKey();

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

            // Настройки пайплайна — это ассет проекта, а не копия на сессию: не вернуть
            // их обратно значит оставить в репозитории результат отладочного нажатия.
            if (_pipeline == null)
                return;

            _pipeline.shadowCascadeCount = _originalCascadeCount;
            _pipeline.shadowDistance = _originalShadowDistance;
            _pipeline.mainLightShadowmapResolution = _originalShadowmapResolution;

            if (_view != null)
                UnityEngine.Object.Destroy(_view.gameObject);
        }

        private static string FormatMilliseconds(double milliseconds)
        {
            return milliseconds > 0d ? milliseconds.ToString(MARKER_FORMAT, CultureInfo.InvariantCulture) + " ms" : NO_VALUE;
        }

        /// <summary>Байты компактно: аллокации на кадр читаются в килобайтах, а не в единицах.</summary>
        private static string FormatBytes(ProfilerRecorder recorder)
        {
            if (recorder.Valid == false)
                return NO_VALUE;

            long bytes = recorder.LastValue;

            return bytes < BYTES_PER_KILOBYTE
                ? bytes + " B"
                : (bytes / BYTES_PER_KILOBYTE).ToString(FRAME_FORMAT, CultureInfo.InvariantCulture) + " KB";
        }

        private static string FormatCount(ProfilerRecorder recorder)
        {
            return recorder.Valid ? recorder.LastValue.ToString() : NO_VALUE;
        }

        private static string FormatMegabytes(long bytes)
        {
            return (bytes / BYTES_PER_MEGABYTE).ToString(MEGABYTE_FORMAT, CultureInfo.InvariantCulture) + " MB";
        }

        private static string FormatMemory(ProfilerRecorder recorder)
        {
            return recorder.Valid ? FormatMegabytes(recorder.LastValue) : NO_VALUE;
        }

        private void TrackWorstFrame()
        {
            float frameSeconds = Time.unscaledDeltaTime;

            if (frameSeconds > _worstFrameSeconds)
                _worstFrameSeconds = frameSeconds;

            _worstFrameCountdown -= frameSeconds;

            if (_worstFrameCountdown > 0f)
                return;

            _worstFrameCountdown = WORST_FRAME_WINDOW_SECONDS;
            _shownWorstFrameSeconds = _worstFrameSeconds;
            _worstFrameSeconds = 0f;
        }

        /// <remarks>
        /// F3 показывает и прячет оверлей, F4 выключает тени чанков. Второй тумблер —
        /// диагностический: он разводит шов геометрии и артефакт карты теней, которые
        /// глазами выглядят одинаково.
        /// </remarks>
        private void ToggleOnKey()
        {
            Keyboard keyboard = Keyboard.current;

            if (keyboard == null)
                return;

            if (keyboard.f3Key.wasPressedThisFrame)
            {
                _view.Toggle();
                _refreshCountdown = 0f;
            }

            if (keyboard.f4Key.wasPressedThisFrame)
            {
                _views.SetShadowCasting(_views.IsShadowCastingEnabled == false);
                _refreshCountdown = 0f;
            }

            if (keyboard.f5Key.wasPressedThisFrame)
            {
                CycleShadowCascades();
                _refreshCountdown = 0f;
            }

            if (keyboard.f6Key.wasPressedThisFrame)
            {
                CycleShadowDistance();
                _refreshCountdown = 0f;
            }

            if (keyboard.f7Key.wasPressedThisFrame)
            {
                CycleShadowmapResolution();
                _refreshCountdown = 0f;
            }
        }

        /// <remarks>
        /// Размер карты теней решает, насколько мелкую деталь тень вообще способна передать.
        /// Вчетверо большая карта стоит вчетверо больше памяти и заметно дороже в заполнении,
        /// поэтому крутить её вслепую нельзя — только сравнивая картинку.
        /// </remarks>
        private void CycleShadowmapResolution()
        {
            if (_pipeline == null)
                return;

            _pipeline.mainLightShadowmapResolution = _pipeline.mainLightShadowmapResolution switch
            {
                <= 1024 => 2048,
                <= 2048 => 4096,
                _ => 1024
            };
        }

        /// <remarks>
        /// Дальность теней и число каскадов — две ручки одного компромисса. Карта теней
        /// одна и того же размера всегда, поэтому чем дальше тени, тем крупнее её тексель
        /// и тем сильнее пляшет край тени; чем ближе — тем резче обрыв там, где тени
        /// кончаются совсем.
        /// </remarks>
        private void CycleShadowDistance()
        {
            if (_pipeline == null)
                return;

            _pipeline.shadowDistance = _pipeline.shadowDistance switch
            {
                >= 100f => 40f,
                >= 80f => 100f,
                >= 60f => 80f,
                >= 40f => 60f,
                _ => 40f
            };
        }

        /// <remarks>
        /// Каскадов у карты теней столько, сколько границ между ними: на каждой такой
        /// границе фильтрация захватывает соседний каскад, и получается тонкая полоса
        /// ложной тени. Перебор 4 → 2 → 1 показывает, сколько полос на самом деле
        /// и уходят ли они вместе с границами.
        /// </remarks>
        private void CycleShadowCascades()
        {
            if (_pipeline == null)
                return;

            _pipeline.shadowCascadeCount = _pipeline.shadowCascadeCount switch
            {
                4 => 2,
                2 => 1,
                _ => 4
            };
        }

        private string BuildText()
        {
            string frameMilliseconds = (Time.unscaledDeltaTime * MILLISECONDS_PER_SECOND)
                .ToString(FRAME_FORMAT, CultureInfo.InvariantCulture);
            string worstMilliseconds = (_shownWorstFrameSeconds * MILLISECONDS_PER_SECOND)
                .ToString(FRAME_FORMAT, CultureInfo.InvariantCulture);
            int framesPerSecond = Time.unscaledDeltaTime > 0f ? Mathf.RoundToInt(1f / Time.unscaledDeltaTime) : 0;
            int usedSlots = _store.SlotCapacity - _store.FreeSlotCount;
            double simulationMilliseconds = _runner.TickMilliseconds;
            double worldMilliseconds = _world.TickMilliseconds;

            return $"frame {frameMilliseconds} ms ({framesPerSecond} fps), worst 1s {worstMilliseconds} ms\n"
                + $"sim tick {FormatMilliseconds(simulationMilliseconds)}, world tick {FormatMilliseconds(worldMilliseconds)}\n"
                + $"chunks: resident {_world.ResidentChunkCount}, meshed {_world.MeshedChunkCount}, drawn {_views.ShownCount}, pool {_views.CreatedCount}\n"
                + $"jobs running: gen {_world.GenerationJobCount}, mesh {_world.MeshJobCount}, store {usedSlots}/{_store.SlotCapacity} slots\n"
                + $"memory: voxels {FormatMegabytes(_store.VoxelMemoryBytes)}, meshes {FormatMegabytes(_views.MeshMemoryBytes)}, process {FormatMemory(_systemMemoryRecorder)}\n"
                + $"draw calls {FormatCount(_drawCallsRecorder)}, view distance {_settings.VisualRadiusChunks} chunks\n"
                + $"projectiles {_game.GetGroup(GameMatcher.Projectile).count}, alloc/frame {FormatBytes(_allocationRecorder)}\n"
                + $"F4 chunk shadows: {(_views.IsShadowCastingEnabled ? "on" : "off")}, F5 cascades: {(_pipeline == null ? NO_VALUE : _pipeline.shadowCascadeCount.ToString())}\n"
                + $"F6 shadow distance: {(_pipeline == null ? NO_VALUE : _pipeline.shadowDistance.ToString(FRAME_FORMAT, CultureInfo.InvariantCulture))} m, F7 shadowmap: {(_pipeline == null ? NO_VALUE : _pipeline.mainLightShadowmapResolution.ToString())}";
        }
    }
}

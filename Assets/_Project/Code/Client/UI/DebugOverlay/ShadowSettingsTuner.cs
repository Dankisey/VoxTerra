using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace _Project.Code.Client.UI.DebugOverlay
{
    /// <summary>
    /// Перебирает настройки теней URP на лету и возвращает исходные при выходе.
    /// </summary>
    /// <remarks>
    /// Вернуть обязательно: пайплайн — ассет проекта, и без возврата отладочное нажатие
    /// осталось бы в репозитории.
    /// </remarks>
    public sealed class ShadowSettingsTuner
    {
        private readonly UniversalRenderPipelineAsset _pipeline;
        private readonly int _originalCascadeCount;
        private readonly float _originalShadowDistance;
        private readonly int _originalShadowmapResolution;

        public ShadowSettingsTuner()
        {
            _pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

            if (_pipeline == null)
                return;

            _originalCascadeCount = _pipeline.shadowCascadeCount;
            _originalShadowDistance = _pipeline.shadowDistance;
            _originalShadowmapResolution = _pipeline.mainLightShadowmapResolution;
        }

        public bool IsAvailable => _pipeline != null;
        public int CascadeCount => _pipeline.shadowCascadeCount;
        public float ShadowDistance => _pipeline.shadowDistance;
        public int ShadowmapResolution => _pipeline.mainLightShadowmapResolution;

        /// <remarks>
        /// На каждой границе каскадов фильтрация захватывает соседний, и выходит полоса
        /// ложной тени. Перебор числа каскадов показывает, уходят ли полосы вместе с границами.
        /// </remarks>
        public void CycleCascades()
        {
            if (IsAvailable == false)
                return;

            _pipeline.shadowCascadeCount = _pipeline.shadowCascadeCount switch
            {
                4 => 2,
                2 => 1,
                _ => 4
            };
        }

        /// <remarks>
        /// Карта теней одного размера: чем дальше тени, тем крупнее тексель и сильнее пляшет край.
        /// </remarks>
        public void CycleDistance()
        {
            if (IsAvailable == false)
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

        public void CycleShadowmapResolution()
        {
            if (IsAvailable == false)
                return;

            _pipeline.mainLightShadowmapResolution = _pipeline.mainLightShadowmapResolution switch
            {
                <= 1024 => 2048,
                <= 2048 => 4096,
                _ => 1024
            };
        }

        public void RestoreOriginal()
        {
            if (IsAvailable == false)
                return;

            _pipeline.shadowCascadeCount = _originalCascadeCount;
            _pipeline.shadowDistance = _originalShadowDistance;
            _pipeline.mainLightShadowmapResolution = _originalShadowmapResolution;
        }
    }
}

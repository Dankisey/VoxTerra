using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    /// <summary>Добавляет к тонировке частей тела краткую вспышку урона, не создавая материалов.</summary>
    /// <remarks>
    /// Одна на персонажей и существ: тела у них собираются по-разному, а вспышка — свойство
    /// общего материала, и красный обязан выглядеть одинаково, по кому бы ни попали.
    /// </remarks>
    public static class DamageFlashPainter
    {
        private static readonly int DamageFlashId = Shader.PropertyToID("_DamageFlash");
        private static readonly int DamageFlashColorId = Shader.PropertyToID("_DamageFlashColor");

        public static void Paint(IReadOnlyList<MeshRenderer> renderers, MaterialPropertyBlock properties, Color color, float weight)
        {
            float value = Mathf.Clamp01(weight);

            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(properties);
                properties.SetColor(DamageFlashColorId, color);
                properties.SetFloat(DamageFlashId, value);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}

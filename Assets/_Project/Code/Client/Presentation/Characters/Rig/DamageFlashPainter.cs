using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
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

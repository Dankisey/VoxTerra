using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class DamageFlashPainter
    {
        private readonly int _damageFlashId = Shader.PropertyToID("_DamageFlash");
        private readonly int _damageFlashColorId = Shader.PropertyToID("_DamageFlashColor");

        public void Paint(IReadOnlyList<MeshRenderer> renderers, MaterialPropertyBlock properties, Color color, float weight)
        {
            float value = Mathf.Clamp01(weight);

            for (int i = 0; i < renderers.Count; i++)
            {
                MeshRenderer renderer = renderers[i];

                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(properties);
                properties.SetColor(_damageFlashColorId, color);
                properties.SetFloat(_damageFlashId, value);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}

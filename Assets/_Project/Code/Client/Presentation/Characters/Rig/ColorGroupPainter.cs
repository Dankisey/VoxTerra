using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class ColorGroupPainter
    {
        private readonly int _skinId = Shader.PropertyToID(ShaderPropertyNames.SKIN_COLOR);
        private readonly int _hairId = Shader.PropertyToID(ShaderPropertyNames.HAIR_COLOR);
        private readonly int _eyeId = Shader.PropertyToID(ShaderPropertyNames.EYE_COLOR);
        private readonly int _clothingId = Shader.PropertyToID(ShaderPropertyNames.CLOTHING_COLOR);

        public void Write(PickedAppearance picked, MaterialPropertyBlock properties)
        {
            properties.SetColor(_skinId, picked.SkinColor);
            properties.SetColor(_hairId, picked.HairColor);
            properties.SetColor(_eyeId, picked.EyeColor);
            properties.SetColor(_clothingId, picked.ClothingColor);
        }

        public Color ColorOf(CharacterColorGroup group, MaterialPropertyBlock properties)
        {
            int id = group switch
            {
                CharacterColorGroup.Skin => _skinId,
                CharacterColorGroup.Hair => _hairId,
                CharacterColorGroup.Eyes => _eyeId,
                CharacterColorGroup.Clothing => _clothingId,
                CharacterColorGroup.SkinLight => _skinId,
                CharacterColorGroup.SkinDark => _skinId,
                CharacterColorGroup.SkinHorn => _skinId,
                _ => 0
            };

            bool hasColor = id != 0 && properties.HasColor(id);

            Color color = hasColor ? properties.GetColor(id) : Color.white;

            return group switch
            {
                CharacterColorGroup.SkinLight => DerivedColor(color, 0.82f, 49f / 255f, 255f / 254f),
                CharacterColorGroup.SkinDark => DerivedColor(color, 0.85f, 0f, 255f / 253f),
                CharacterColorGroup.SkinHorn => DerivedColor(color, 0.4f, 10f / 255f, 255f / 252f),
                _ => color
            };
        }

        private Color DerivedColor(Color color, float scale, float offset, float markerScale)
        {
            return new Color(
                Mathf.Clamp01(color.r * scale + offset) * markerScale,
                Mathf.Clamp01(color.g * scale + offset) * markerScale,
                Mathf.Clamp01(color.b * scale + offset) * markerScale,
                color.a
            );
        }
    }
}

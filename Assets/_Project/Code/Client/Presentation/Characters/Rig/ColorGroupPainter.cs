using System.Globalization;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    // Ramp colors are written as vectors, so the shader reads them raw, the same way it reads vertex and block colors.
    public sealed class ColorGroupPainter
    {
        public const int PALE_FUR_STEP = 1;
        public const int PALE_FUR_SHADE_STEP = 2;
        public const float PALE_FUR_SHARE = 0.83f;
        public const float PALE_FUR_SHADE_SHARE = 0.55f;

        private readonly Color _paleFurWhite = new(238f / 255f, 238f / 255f, 231f / 255f);
        private readonly int[] _skinIds;
        private readonly int[] _hairIds;
        private readonly int[] _eyeIds;
        private readonly int[] _clothingIds;

        public ColorGroupPainter()
        {
            _skinIds = StepIdsOf(ShaderPropertyNames.SKIN_COLOR);
            _hairIds = StepIdsOf(ShaderPropertyNames.HAIR_COLOR);
            _eyeIds = StepIdsOf(ShaderPropertyNames.EYE_COLOR);
            _clothingIds = StepIdsOf(ShaderPropertyNames.CLOTHING_COLOR);
        }

        public void Write(PickedAppearance picked, MaterialPropertyBlock properties)
        {
            WriteRamp(picked.SkinColor, _skinIds, properties);
            WriteRamp(picked.HairColor, _hairIds, properties);
            WriteRamp(picked.EyeColor, _eyeIds, properties);
            WriteRamp(picked.ClothingColor, _clothingIds, properties);
        }

        public Color ColorOf(CharacterColorGroup group, int step, MaterialPropertyBlock properties)
        {
            bool isDerivedFromSkin = group == CharacterColorGroup.SkinLight
                || group == CharacterColorGroup.SkinDark
                || group == CharacterColorGroup.SkinHorn;
            int rampStep = isDerivedFromSkin ? 0 : Mathf.Clamp(step, 0, ColorRamp.STEP_COUNT - 1);

            int[] ids = group switch
            {
                CharacterColorGroup.Skin => _skinIds,
                CharacterColorGroup.Hair => _hairIds,
                CharacterColorGroup.Eyes => _eyeIds,
                CharacterColorGroup.Clothing => _clothingIds,
                CharacterColorGroup.SkinLight => _skinIds,
                CharacterColorGroup.SkinDark => _skinIds,
                CharacterColorGroup.SkinHorn => _skinIds,
                _ => null
            };

            bool hasColor = ids != null && properties.HasVector(ids[rampStep]);

            Color color = hasColor ? (Color)properties.GetVector(ids[rampStep]) : Color.white;

            bool isPaleFur = group == CharacterColorGroup.SkinLight && step == PALE_FUR_STEP;
            bool isPaleFurShade = group == CharacterColorGroup.SkinLight && step == PALE_FUR_SHADE_STEP;

            if (isPaleFur)
                return Color.Lerp(color, _paleFurWhite, PALE_FUR_SHARE);

            if (isPaleFurShade)
                return Color.Lerp(color, _paleFurWhite, PALE_FUR_SHADE_SHARE);

            return group switch
            {
                CharacterColorGroup.SkinLight => DerivedColor(color, 0.82f, 49f / 255f, 255f / 254f),
                CharacterColorGroup.SkinDark => DerivedColor(color, 0.85f, 0f, 255f / 253f),
                CharacterColorGroup.SkinHorn => DerivedColor(color, 0.4f, 10f / 255f, 255f / 252f),
                _ => color
            };
        }

        private int[] StepIdsOf(string baseName)
        {
            int[] ids = new int[ColorRamp.STEP_COUNT];
            ids[0] = Shader.PropertyToID(baseName);

            for (int step = 1; step < ColorRamp.STEP_COUNT; step++)
            {
                string stepName = baseName + ShaderPropertyNames.SHADE_STEP_SUFFIX + step.ToString(CultureInfo.InvariantCulture);
                ids[step] = Shader.PropertyToID(stepName);
            }

            return ids;
        }

        private void WriteRamp(ColorRamp ramp, int[] ids, MaterialPropertyBlock properties)
        {
            for (int step = 0; step < ids.Length; step++)
                properties.SetVector(ids[step], ramp.StepAt(step));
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

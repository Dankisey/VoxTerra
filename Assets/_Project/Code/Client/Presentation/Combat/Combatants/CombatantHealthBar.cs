using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Полоска здоровья над бойцом: подложка и заливка, всегда лицом к камере.</summary>
    /// <remarks>
    /// Два тонких кубика на материале областей: он unlit и прозрачный, и полоска не уходит в тень
    /// вместе с миром. Цвет — через <see cref="MaterialPropertyBlock"/>, заливка рисуется поверх
    /// подложки порядком сортировки, а не глубиной: материал глубину не пишет.
    /// </remarks>
    public sealed class CombatantHealthBar
    {
        private const string ROOT_NAME = "CombatantHealthBar";
        private const float HALF = 0.5f;
        private const float BOTH_SIDES = 2f;
        private const float THICKNESS_SHARE = 0.1f;
        private const float FILL_INSET_SHARE = 0.15f;
        private const int BACKGROUND_SORTING_ORDER = 40;
        private const int FILL_SORTING_ORDER = 41;

        private static readonly int _tintId = Shader.PropertyToID("_Tint");

        private readonly GameObject _root;
        private readonly Transform _fill;
        private readonly HealthBarSettings _settings;
        private readonly float _scale;

        public CombatantHealthBar(Mesh cube, Material material, HealthBarSettings settings, float scale)
        {
            _settings = settings;
            _scale = scale;
            _root = new GameObject(ROOT_NAME);
            _root.transform.localScale = Vector3.one * scale;

            float thickness = settings.Height * THICKNESS_SHARE;
            Transform background = CreatePiece("Background", cube, material, settings.BackgroundColor, BACKGROUND_SORTING_ORDER);
            background.localScale = new Vector3(settings.Width, settings.Height, thickness);

            _fill = CreatePiece("Fill", cube, material, settings.FillColor, FILL_SORTING_ORDER);
            Hide();
        }

        public void Show(Vector3 topOfBody, float healthShare, Transform camera)
        {
            float share = Mathf.Clamp01(healthShare);
            float inset = _settings.Height * FILL_INSET_SHARE;
            float fullFillWidth = _settings.Width - inset * BOTH_SIDES;
            float fillWidth = fullFillWidth * share;
            float fillHeight = _settings.Height - inset * BOTH_SIDES;
            float fillThickness = _settings.Height * THICKNESS_SHARE;

            float fillCenter = -fullFillWidth * HALF + fillWidth * HALF;
            _fill.localPosition = new Vector3(fillCenter, 0f, -fillThickness);
            _fill.localScale = new Vector3(fillWidth, fillHeight, fillThickness);

            _root.transform.position = topOfBody + Vector3.up * (_settings.GapAboveBody * _scale);

            if (camera != null)
                _root.transform.rotation = camera.rotation;

            if (_root.activeSelf == false)
                _root.SetActive(true);
        }

        public void Hide()
        {
            if (_root.activeSelf)
                _root.SetActive(false);
        }

        public void Destroy()
        {
            Object.Destroy(_root);
        }

        private Transform CreatePiece(string name, Mesh cube, Material material, Color color, int sortingOrder)
        {
            GameObject piece = new GameObject(name);
            piece.transform.SetParent(_root.transform, false);

            MeshRenderer renderer = piece.AddComponent<MeshRenderer>();
            piece.AddComponent<MeshFilter>().sharedMesh = cube;
            renderer.sharedMaterial = material;
            renderer.sortingOrder = sortingOrder;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(_tintId, color);
            renderer.SetPropertyBlock(properties);

            return piece.transform;
        }
    }
}

using _Project.Code.Client.Presentation.Combat.Zones;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Метка удара одного бойца: кольцо по краю круга и заливка из середины.</summary>
    /// <remarks>Меши строятся под радиус круга и пересобираются, только когда он меняется; заливка растёт масштабом.</remarks>
    public sealed class StrikeMarker
    {
        private const float RADIUS_TOLERANCE = 0.001f;
        private const float MIN_FILL_SCALE = 0.001f;
        private const int MIN_RING_CUBES = 8;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly GameObject _root;
        private readonly MeshFilter _ring;
        private readonly MeshFilter _fill;
        private readonly Transform _fillTransform;
        private readonly StrikeMarkerVisual _visual;

        private float _radius;

        public StrikeMarker(StrikeMarkerVisual visual, Material material)
        {
            _visual = visual;
            _root = new GameObject("StrikeMarker");
            _ring = AddPart("Ring", material, visual.RingColor);
            _fill = AddPart("Fill", material, visual.FillColor);
            _fillTransform = _fill.transform;
            _root.SetActive(false);
        }

        /// <param name="center">Середина круга на уровне ступней атакующего.</param>
        /// <param name="fillShare">Доля замаха: от нуля до единицы к удару.</param>
        public void Show(Vector3 center, float radius, float fillShare)
        {
            if (Mathf.Abs(radius - _radius) > RADIUS_TOLERANCE)
                Rebuild(radius);

            float scale = Mathf.Max(MIN_FILL_SCALE, Mathf.Clamp01(fillShare));
            _fillTransform.localScale = new Vector3(scale, 1f, scale);
            _root.transform.position = center + Vector3.up * _visual.Lift;
            _root.SetActive(true);
        }

        public void Hide()
        {
            _root.SetActive(false);
        }

        public void Destroy()
        {
            Object.Destroy(_ring.sharedMesh);
            Object.Destroy(_fill.sharedMesh);
            Object.Destroy(_root);
        }

        private void Rebuild(float radius)
        {
            _radius = radius;
            int ringCubes = Mathf.Max(MIN_RING_CUBES, Mathf.CeilToInt(2f * Mathf.PI * radius * _visual.RingCubesPerMeter));
            Replace(_ring, AreaMesh.Ring(radius, _visual.CubeSize, ringCubes));
            Replace(_fill, AreaMesh.Disc(radius, _visual.CubeSize));
        }

        private static void Replace(MeshFilter filter, Mesh mesh)
        {
            if (filter.sharedMesh != null)
                Object.Destroy(filter.sharedMesh);

            filter.sharedMesh = mesh;
        }

        private MeshFilter AddPart(string name, Material material, Color color)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(_root.transform, false);

            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(TintId, color);
            renderer.SetPropertyBlock(properties);

            return part.AddComponent<MeshFilter>();
        }
    }
}

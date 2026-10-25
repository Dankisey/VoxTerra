using _Project.Code.Client.Presentation.Combat.Zones;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class StrikeMarker
    {
        private const float RADIUS_TOLERANCE = 0.001f;
        private const float MIN_FILL_SCALE = 0.001f;
        private const int MIN_RING_CUBES = 8;

        private readonly int _tintId = Shader.PropertyToID(ShaderPropertyNames.TINT);

        private readonly GameObject _root;
        private readonly MeshFilter _ring;
        private readonly MeshFilter _fill;
        private readonly Transform _fillTransform;
        private readonly StrikeMarkerVisual _visual;

        private float _radius;
        private readonly AreaMesh _areaMesh;

        public StrikeMarker(StrikeMarkerVisual visual, Material material, AreaMesh areaMeshDependency)
        {
            _areaMesh = areaMeshDependency;
            _visual = visual;
            _root = new GameObject("StrikeMarker");
            _ring = AddPart("Ring", material, visual.RingColor);
            _fill = AddPart("Fill", material, visual.FillColor);
            _fillTransform = _fill.transform;
            _root.SetActive(false);
        }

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
            Replace(_ring, _areaMesh.Ring(radius, _visual.CubeSize, ringCubes));
            Replace(_fill, _areaMesh.Disc(radius, _visual.CubeSize));
        }

        private void Replace(MeshFilter filter, Mesh mesh)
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
            properties.SetColor(_tintId, color);
            renderer.SetPropertyBlock(properties);

            return part.AddComponent<MeshFilter>();
        }
    }
}

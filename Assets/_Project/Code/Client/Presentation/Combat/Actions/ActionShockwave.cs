using _Project.Code.Client.Presentation.Combat.Zones;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    public sealed class ActionShockwave
    {
        private const int CUBES = 80;
        private const float HALF = 0.5f;
        private const float LIFT = 0.12f;
        private const float MIN_SCALE = 0.001f;
        private readonly int _tintId = Shader.PropertyToID(ShaderPropertyNames.TINT);

        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly ShockwaveActionVisualData _visual;
        private float _age;
        private readonly AreaMesh _areaMesh;

        public ActionShockwave(Vector3 feet, ShockwaveActionVisualData visual, Material material, AreaMesh areaMeshDependency)
        {
            _areaMesh = areaMeshDependency;
            _visual = visual;
            _root = new GameObject("ActionShockwave");
            _root.transform.position = feet + Vector3.up * LIFT;
            float radius = Mathf.Max(0f, visual.Radius - visual.CubeSize * HALF);
            _mesh = _areaMesh.Ring(radius, visual.CubeSize, CUBES);
            _root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = _root.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            Advance(0f);
        }

        public bool IsFinished => _root == null || _age >= _visual.DurationSeconds;

        public void Advance(float deltaTime)
        {
            if (_root == null)
                return;

            _age += deltaTime;
            float share = Mathf.Clamp01(_age / _visual.DurationSeconds);
            float scale = Mathf.Max(MIN_SCALE, share);
            _root.transform.localScale = new Vector3(scale, 1f, scale);
            Color color = _visual.Color;
            color.a *= 1f - share;
            _properties.SetColor(_tintId, color);
            _renderer.SetPropertyBlock(_properties);
        }

        public void Destroy()
        {
            if (_mesh != null)
                Object.Destroy(_mesh);

            if (_root != null)
                Object.Destroy(_root);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Одно кольцо вращающихся звёзд и их золотых следов над видимой головой.</summary>
    public sealed class StaggerStars
    {
        private const float FULL_TURN = 360f;
        private const float FULL_TURN_RADIANS = Mathf.PI * 2f;
        private const float TRAIL_MIN_VERTEX_DISTANCE = 0.025f;
        private const float MAX_TRAIL_TRAVEL_SQUARED = 4f;
        private const float PITCH_SPIN_SHARE = 0.6f;
        private const float YAW_SPIN_SHARE = 0.85f;

        private static readonly int _tintId = Shader.PropertyToID("_Tint");

        private readonly GameObject _root;
        private readonly Transform[] _stars;
        private readonly MeshRenderer[] _renderers;
        private readonly TrailRenderer[] _trails;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly StaggerStarsVisual _visual;

        private float _elapsedSeconds;

        public StaggerStars(Mesh mesh, Material cubeMaterial, Material trailMaterial, StaggerStarsVisual visual)
        {
            _visual = visual;
            // Отдельный корень: обход обводки тела не должен захватить звёзды и их следы.
            _root = new GameObject("StaggerStars");
            _root.SetActive(false);
            _stars = new Transform[visual.Count];
            _renderers = new MeshRenderer[visual.Count];
            _trails = new TrailRenderer[visual.Count];

            for (int index = 0; index < _stars.Length; index++)
                CreateStar(index, mesh, cubeMaterial, trailMaterial);
        }

        public void Show(Vector3 headTop, float bodyScale, float deltaTime, float opacity)
        {
            Vector3 center = headTop + Vector3.up * (_visual.GapAboveHead * bodyScale);
            bool wasShown = _root.activeSelf;
            bool hasJumped = wasShown && (center - _root.transform.position).sqrMagnitude > MAX_TRAIL_TRAVEL_SQUARED;

            if (wasShown == false)
                _elapsedSeconds = 0f;

            _elapsedSeconds += deltaTime;
            _root.transform.position = center;
            _root.transform.localScale = Vector3.one * bodyScale;
            _properties.SetColor(_tintId, new Color(1f, 1f, 1f, opacity));

            for (int index = 0; index < _stars.Length; index++)
            {
                float phaseDegrees = FULL_TURN * index / _stars.Length;
                float angle = (phaseDegrees + _elapsedSeconds * _visual.OrbitDegreesPerSecond) * Mathf.Deg2Rad;
                float bobAngle = _elapsedSeconds * _visual.BobCyclesPerSecond * FULL_TURN_RADIANS + phaseDegrees * Mathf.Deg2Rad;
                Vector3 position = new Vector3(
                    Mathf.Cos(angle) * _visual.OrbitRadius,
                    Mathf.Sin(bobAngle) * _visual.BobHeight,
                    Mathf.Sin(angle) * _visual.OrbitRadius
                );

                _stars[index].localPosition = position;
                float spinDegrees = _elapsedSeconds * _visual.SpinDegreesPerSecond;
                _stars[index].localRotation = Quaternion.Euler(
                    phaseDegrees + spinDegrees * PITCH_SPIN_SHARE,
                    spinDegrees * YAW_SPIN_SHARE,
                    spinDegrees
                );
                _renderers[index].SetPropertyBlock(_properties);
                _trails[index].SetPropertyBlock(_properties);
                _trails[index].widthMultiplier = _visual.TrailWidth * bodyScale;
            }

            _root.SetActive(true);

            if (wasShown == false || hasJumped)
                RestartTrails();
        }

        public void Hide()
        {
            if (_root == null || _root.activeSelf == false)
                return;

            foreach (TrailRenderer trail in _trails)
            {
                trail.emitting = false;
                trail.Clear();
            }

            _root.SetActive(false);
        }

        public void Destroy()
        {
            Hide();

            if (_root != null)
                Object.Destroy(_root);
        }

        private void CreateStar(int index, Mesh mesh, Material cubeMaterial, Material trailMaterial)
        {
            GameObject star = new GameObject("GoldCube");
            star.transform.SetParent(_root.transform, false);
            star.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = star.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = cubeMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            _stars[index] = star.transform;
            _renderers[index] = renderer;

            TrailRenderer trail = star.AddComponent<TrailRenderer>();
            trail.sharedMaterial = trailMaterial;
            trail.time = _visual.TrailSeconds;
            trail.minVertexDistance = TRAIL_MIN_VERTEX_DISTANCE;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.colorGradient = TrailGradient();
            trail.alignment = LineAlignment.View;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.emitting = false;
            trail.autodestruct = false;
            _trails[index] = trail;
        }

        private Gradient TrailGradient()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(_visual.HighlightColor, 0f), new GradientColorKey(_visual.MainColor, 1f) },
                new[] { new GradientAlphaKey(_visual.TrailOpacity, 0f), new GradientAlphaKey(0f, 1f) }
            );

            return gradient;
        }

        private void RestartTrails()
        {
            foreach (TrailRenderer trail in _trails)
            {
                trail.Clear();
                trail.emitting = true;
            }
        }
    }
}

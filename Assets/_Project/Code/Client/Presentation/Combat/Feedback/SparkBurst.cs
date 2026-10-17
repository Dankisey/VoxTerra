using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Вспышка искр в одной точке: кубики разлетаются веером и гаснут к концу срока.</summary>
    /// <remarks>
    /// Кубики, а не частицы — мир набран вокселями. Каждая искра — свой объект с общим мешем:
    /// летят они по своим дугам, а вспышка событие редкое.
    /// </remarks>
    public sealed class SparkBurst
    {
        private const float MIN_LIFETIME_SECONDS = 0.0001f;
        private const float MIN_SCALE = 0.05f;
        private const float MIN_RISE = 0.2f;
        private const float MAX_RISE = 1f;
        private const float FULL_TURN = Mathf.PI * 2f;

        private const int ANGLE_CHANNEL = 1;
        private const int RISE_CHANNEL = 2;
        private const int SPEED_CHANNEL = 3;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly GameObject _root;
        private readonly Transform[] _sparks;
        private readonly Vector3[] _velocities;
        private readonly MeshRenderer[] _renderers;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly SparkVisual _visual;
        private readonly Color _color;

        private float _elapsedSeconds;

        /// <param name="color">Цвет кубиков: обычно цвет вспышки, у вспышки из земли — цвет блока.</param>
        public SparkBurst(Vector3 position, uint seed, SparkVisual visual, Color color, Mesh mesh, Material material)
        {
            _visual = visual;
            _color = color;
            _root = new GameObject("ParrySparks");
            _root.transform.position = position;
            _sparks = new Transform[visual.Count];
            _velocities = new Vector3[visual.Count];
            _renderers = new MeshRenderer[visual.Count];

            for (int index = 0; index < visual.Count; index++)
            {
                _velocities[index] = LaunchVelocityOf(seed, index);
                _renderers[index] = CreateSpark(mesh, material);
                _sparks[index] = _renderers[index].transform;
            }

            Advance(0f);
        }

        /// <summary>Возвращает <c>true</c>, когда вспышка догорела и её пора убрать.</summary>
        public bool IsFinished => _elapsedSeconds >= Lifetime;

        private float Lifetime => Mathf.Max(_visual.LifetimeSeconds, MIN_LIFETIME_SECONDS);

        public void Advance(float deltaTime)
        {
            _elapsedSeconds += deltaTime;

            float burnedShare = Mathf.Clamp01(_elapsedSeconds / Lifetime);
            float remainingShare = 1f - burnedShare;
            Color color = _color;
            color.a = _color.a * remainingShare;
            _properties.SetColor(TintId, color);

            for (int index = 0; index < _sparks.Length; index++)
            {
                _velocities[index] += Vector3.down * (_visual.Gravity * deltaTime);
                _sparks[index].localPosition += _velocities[index] * deltaTime;
                _sparks[index].localScale = Vector3.one * Mathf.Max(remainingShare, MIN_SCALE);
                _renderers[index].SetPropertyBlock(_properties);
            }
        }

        public void Destroy()
        {
            Object.Destroy(_root);
        }

        /// <remarks>Вверх и в стороны, а не шаром: половина шара ушла бы в землю и просто исчезла.</remarks>
        private Vector3 LaunchVelocityOf(uint seed, int index)
        {
            float angle = SeededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
            float rise = Mathf.Lerp(MIN_RISE, MAX_RISE, SeededFraction.Of(seed, index, RISE_CHANNEL));
            float speed = Mathf.Lerp(_visual.MinSpeed, _visual.MaxSpeed, SeededFraction.Of(seed, index, SPEED_CHANNEL));
            float flat = Mathf.Sqrt(Mathf.Max(0f, 1f - rise * rise));
            Vector3 direction = new Vector3(Mathf.Cos(angle) * flat, rise, Mathf.Sin(angle) * flat);

            return direction * speed;
        }

        private MeshRenderer CreateSpark(Mesh mesh, Material material)
        {
            GameObject spark = new GameObject("Spark");
            spark.transform.SetParent(_root.transform, false);
            spark.transform.localScale = Vector3.one;
            spark.AddComponent<MeshFilter>().sharedMesh = mesh;

            MeshRenderer renderer = spark.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return renderer;
        }
    }
}

using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Вспышка искр в одной точке: кубики, разлетающиеся веером и гаснущие на исходе срока.
    /// </summary>
    /// <remarks>
    /// <b>Кубики, а не частицы.</b> Причина та же, по которой из кубиков собраны области зон:
    /// мир набран вокселями, и мягкий билборд в нём читается как эффект из другой игры.
    ///
    /// Каждая искра — свой объект с общим мешем кубика, а не кусок одного пересобираемого
    /// меша: искры летят по своим дугам, и общий меш пришлось бы перезаписывать каждый кадр.
    /// Объектов немного, а вспышка событие редкое.
    ///
    /// Разлёт берётся из целочисленного хэша, а не из <c>Random</c>: у парирования два зрителя
    /// как минимум — тот, кто парировал, и тот, кого прервали, — и вспышка обязана выглядеть
    /// у них одинаково.
    /// </remarks>
    public sealed class SparkBurst
    {
        private static readonly int _tintId = Shader.PropertyToID("_Tint");

        private readonly GameObject _root;
        private readonly Transform[] _sparks;
        private readonly Vector3[] _velocities;
        private readonly MeshRenderer[] _renderers;
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly SparkVisual _visual;

        private float _elapsedSeconds;

        public SparkBurst(Vector3 position, uint seed, SparkVisual visual, Mesh mesh, Material material)
        {
            _visual = visual;
            _root = new GameObject("ParrySparks");
            _root.transform.position = position;
            _sparks = new Transform[visual.Count];
            _velocities = new Vector3[visual.Count];
            _renderers = new MeshRenderer[visual.Count];

            for (int index = 0; index < visual.Count; index++)
                Create(index, seed, mesh, material);

            Advance(0f);
        }

        /// <summary>Возвращает <c>true</c>, когда вспышка догорела и её пора убрать.</summary>
        public bool Advance(float deltaTime)
        {
            _elapsedSeconds += deltaTime;

            float life = Mathf.Max(_visual.LifetimeSeconds, 0.0001f);
            float share = Mathf.Clamp01(_elapsedSeconds / life);
            Color color = _visual.Color;
            color.a = _visual.Color.a * (1f - share);
            _properties.SetColor(_tintId, color);

            for (int index = 0; index < _sparks.Length; index++)
            {
                _velocities[index] += Vector3.down * (_visual.Gravity * deltaTime);
                _sparks[index].localPosition += _velocities[index] * deltaTime;
                _sparks[index].localScale = Vector3.one * Mathf.Max(1f - share, 0.05f);
                _renderers[index].SetPropertyBlock(_properties);
            }

            return _elapsedSeconds >= life;
        }

        public void Destroy()
        {
            Object.Destroy(_root);
        }

        /// <remarks>
        /// Разлёт идёт вверх и в стороны, а не ровным шаром: искры от встречи клинков сыплются
        /// от точки удара, и половина шара, уходящая в землю, на экране просто исчезает.
        /// </remarks>
        private void Create(int index, uint seed, Mesh mesh, Material material)
        {
            float angle = Fraction(seed, index, 1) * Mathf.PI * 2f;
            float rise = Mathf.Lerp(0.2f, 1f, Fraction(seed, index, 2));
            float speed = Mathf.Lerp(_visual.MinSpeed, _visual.MaxSpeed, Fraction(seed, index, 3));
            float flat = Mathf.Sqrt(Mathf.Max(0f, 1f - rise * rise));

            GameObject spark = new GameObject("Spark");
            spark.transform.SetParent(_root.transform, false);
            spark.transform.localScale = Vector3.one;
            spark.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = spark.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            _sparks[index] = spark.transform;
            _renderers[index] = renderer;
            _velocities[index] = new Vector3(Mathf.Cos(angle) * flat, rise, Mathf.Sin(angle) * flat) * speed;
        }

        /// <summary>Число от нуля до единицы из целочисленного хэша: одинаковое на всех машинах.</summary>
        private static float Fraction(uint seed, int index, int channel)
        {
            uint hash = seed * 747796405u + (uint)index * 2891336453u + (uint)channel * 668265263u;
            hash ^= hash >> 15;
            hash *= 2246822519u;
            hash ^= hash >> 13;
            hash *= 3266489917u;
            hash ^= hash >> 16;

            return (hash & 0xFFFFFFu) / (float)0x1000000u;
        }
    }
}

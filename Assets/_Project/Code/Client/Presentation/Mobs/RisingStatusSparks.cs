using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Feedback;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class RisingStatusSparks
    {
        internal const string ROOT_NAME = "StatusSparks";
        private const float FULL_TURN = Mathf.PI * 2f;
        private const float MIN_LIFETIME = 0.05f;
        private const float START_HEIGHT_SHARE = 0.2f;
        private const float HEIGHT_SPREAD_SHARE = 0.55f;
        private const int ANGLE_CHANNEL = 1;
        private const int HEIGHT_CHANNEL = 2;

        private GameObject _root;
        private Mesh _mesh;
        private Transform[] _sparks;
        private MobStatusLook _look;
        private float _elapsed;
        private readonly SeededFraction _seededFraction;

        public RisingStatusSparks(SeededFraction seededFractionDependency)
        {
            _seededFraction = seededFractionDependency;
        }

        public void Show(MobStatusLook look, Material material, uint seed, Vector3 feet, float height, float radius, float deltaTime)
        {
            if (material == null)
                return;

            if (_root == null || _look != look)
            {
                Destroy();
                Create(look, material);
            }

            _root.SetActive(true);
            _root.transform.position = feet;
            _elapsed += deltaTime;
            float lifetime = Mathf.Max(MIN_LIFETIME, look.SparkLifetimeSeconds);

            for (int index = 0; index < _sparks.Length; index++)
            {
                float time = _elapsed + lifetime * index / _sparks.Length;
                int cycle = Mathf.FloorToInt(time / lifetime);
                float age = Mathf.Repeat(time, lifetime);
                float share = age / lifetime;
                int roll = index + cycle * _sparks.Length;
                float angle = _seededFraction.Of(seed, roll, ANGLE_CHANNEL) * FULL_TURN;
                float startHeight = height * (START_HEIGHT_SHARE + HEIGHT_SPREAD_SHARE * _seededFraction.Of(seed, roll, HEIGHT_CHANNEL));
                float size = look.SparkSize * Mathf.Sin(share * Mathf.PI);
                _sparks[index].localPosition = new Vector3(Mathf.Cos(angle) * radius, startHeight + age * look.SparkRiseSpeed, Mathf.Sin(angle) * radius);
                _sparks[index].localScale = Vector3.one * size;
            }
        }

        public void Hide()
        {
            if (_root != null)
                _root.SetActive(false);

            _elapsed = 0f;
        }

        public void Destroy()
        {
            DestroyObject(_root);
            DestroyObject(_mesh);
            _root = null;
            _mesh = null;
            _sparks = null;
            _look = null;
            _elapsed = 0f;
        }

        private void Create(MobStatusLook look, Material material)
        {
            _look = look;
            _root = new GameObject(ROOT_NAME);
            _sparks = new Transform[Mathf.Max(1, look.SparkCount)];
            CubeMeshBuilder builder = new CubeMeshBuilder(1);
            builder.AddCube(Vector3.zero, 1f, look.Color);
            _mesh = builder.Build("StatusSpark");

            for (int index = 0; index < _sparks.Length; index++)
            {
                GameObject spark = new GameObject("Spark");
                spark.transform.SetParent(_root.transform, false);
                spark.AddComponent<MeshFilter>().sharedMesh = _mesh;
                MeshRenderer renderer = spark.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                _sparks[index] = spark.transform;
            }
        }

        private void DestroyObject(Object item)
        {
            if (item == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(item);
            else
                Object.DestroyImmediate(item);
        }
    }
}

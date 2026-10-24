using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Scatter
{
    public sealed class VoxelScatter
    {
        public const string ROOT_NAME = "VoxelScatter";

        private const float UNIT_CUBE = 1f;
        private const float HALF = 0.5f;
        private const int CUBE_CORNERS = 24;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly List<ScatterCube> _cubes;
        private readonly ScatterCubeMover _mover;
        private readonly VoxelScatterMotion _motion;
        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly Vector3[] _corners;
        private readonly Vector3[] _vertices;

        private float _elapsedSeconds;

        public VoxelScatter(IReadOnlyList<ScatterCube> cubes, ScatterCubeMover mover, VoxelScatterMotion motion, Material material)
        {
            _mover = mover;
            _motion = motion;
            _cubes = FreeCubesOf(cubes, mover);
            _mesh = BuildMesh(_cubes);
            _corners = _mesh.vertices;
            _vertices = new Vector3[_corners.Length];
            _root = CreateRoot(_mesh, material);

            WriteVertices();
        }

        public IReadOnlyList<ScatterCube> Cubes => _cubes;

        public bool IsFinished => _elapsedSeconds >= _motion.LifetimeSeconds || AreAllGone();

        public void Advance(float deltaTime)
        {
            _elapsedSeconds += deltaTime;

            for (int index = 0; index < _cubes.Count; index++)
            {
                ScatterCube cube = _cubes[index];
                _mover.Move(ref cube, deltaTime);
                _cubes[index] = cube;
            }

            WriteVertices();
        }

        public float ScaleOf(int index)
        {
            if (_cubes[index].IsGone)
                return 0f;

            float remainingSeconds = _cubes[index].LifetimeSeconds - _elapsedSeconds;

            return Mathf.Clamp01(remainingSeconds / _motion.ShrinkSeconds);
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);

            if (_mesh != null)
                Object.Destroy(_mesh);
        }

        private bool AreAllGone()
        {
            foreach (ScatterCube cube in _cubes)
            {
                if (cube.IsGone == false)
                    return false;
            }

            return true;
        }

        private static List<ScatterCube> FreeCubesOf(IReadOnlyList<ScatterCube> cubes, ScatterCubeMover mover)
        {
            List<ScatterCube> free = new List<ScatterCube>(cubes.Count);

            foreach (ScatterCube cube in cubes)
            {
                if (mover.IsInsideBlock(cube.Position) == false)
                    free.Add(cube);
            }

            return free;
        }

        private static Mesh BuildMesh(List<ScatterCube> cubes)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(cubes.Count);

            foreach (ScatterCube cube in cubes)
                builder.AddCube(Vector3.zero, UNIT_CUBE, cube.Color);

            Mesh mesh = builder.Build(ROOT_NAME);
            mesh.MarkDynamic();

            return mesh;
        }

        private static GameObject CreateRoot(Mesh mesh, Material material)
        {
            GameObject root = new GameObject(ROOT_NAME);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;

            MeshRenderer renderer = root.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;

            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(TintId, Color.white);
            renderer.SetPropertyBlock(properties);

            return root;
        }

        // Shrink toward the bottom so settled cubes stay on the ground.
        private void WriteVertices()
        {
            for (int index = 0; index < _cubes.Count; index++)
            {
                float fullSize = _cubes[index].Size;
                float size = fullSize * ScaleOf(index);
                float sinking = (fullSize - size) * HALF;
                Vector3 center = _cubes[index].Position + Vector3.down * sinking;
                int first = index * CUBE_CORNERS;

                for (int corner = first; corner < first + CUBE_CORNERS; corner++)
                    _vertices[corner] = center + _corners[corner] * size;
            }

            _mesh.vertices = _vertices;
            _mesh.RecalculateBounds();
        }
    }
}

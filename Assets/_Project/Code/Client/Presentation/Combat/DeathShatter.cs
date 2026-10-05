using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Одно рассыпавшееся тело: кубики летят, падают, ложатся и съёживаются к концу срока.</summary>
    /// <remarks>
    /// Все кубики — один меш, который переписывается каждый кадр: тел может рассыпаться сразу много,
    /// а сотня объектов на каждое было бы дороже одной перезаписи вершин. Цвета, нормали и треугольники
    /// задаются один раз; кубики не вращаются, поэтому меняются только позиции вершин. Рисуется материалом
    /// тела — свет и тень те же, что у живого тела. Корень отдельный и ни к кому не привязан: тело
    /// существа исчезает раньше, чем догорят его кубики.
    /// </remarks>
    public sealed class DeathShatter
    {
        public const string ROOT_NAME = "DeathShatter";

        private const float UNIT_CUBE = 1f;
        private const float HALF = 0.5f;
        private const int CUBE_CORNERS = 24;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly List<ShatterCube> _cubes;
        private readonly ShatterCubeMover _mover;
        private readonly DeathShatterVisual _visual;
        private readonly GameObject _root;
        private readonly Mesh _mesh;
        private readonly Vector3[] _corners;
        private readonly Vector3[] _vertices;

        private float _elapsedSeconds;

        public DeathShatter(IReadOnlyList<ShatterCube> cubes, ShatterCubeMover mover, DeathShatterVisual visual, Material material)
        {
            _mover = mover;
            _visual = visual;
            _cubes = FreeCubesOf(cubes, mover);
            _mesh = BuildMesh(_cubes);
            _corners = _mesh.vertices;
            _vertices = new Vector3[_corners.Length];
            _root = CreateRoot(_mesh, material);

            WriteVertices();
        }

        public IReadOnlyList<ShatterCube> Cubes => _cubes;

        /// <summary>Возвращает <c>true</c>, когда все кубики исчезли и тело можно убрать.</summary>
        public bool Advance(float deltaTime)
        {
            _elapsedSeconds += deltaTime;

            for (int index = 0; index < _cubes.Count; index++)
            {
                ShatterCube cube = _cubes[index];
                _mover.Move(ref cube, deltaTime);
                _cubes[index] = cube;
            }

            WriteVertices();

            return _elapsedSeconds >= _visual.LifetimeSeconds;
        }

        /// <summary>Доля размера кубика сейчас: единица до последних секунд его жизни, затем убывает к нулю.</summary>
        public float ScaleOf(int index)
        {
            float remainingSeconds = _cubes[index].LifetimeSeconds - _elapsedSeconds;

            return Mathf.Clamp01(remainingSeconds / _visual.ShrinkSeconds);
        }

        public void Destroy()
        {
            if (_root != null)
                Object.Destroy(_root);

            if (_mesh != null)
                Object.Destroy(_mesh);
        }

        /// <remarks>Кубик, родившийся внутри блока, — тело стояло вплотную к стене — выпускать некуда.</remarks>
        private static List<ShatterCube> FreeCubesOf(IReadOnlyList<ShatterCube> cubes, ShatterCubeMover mover)
        {
            List<ShatterCube> free = new List<ShatterCube>(cubes.Count);

            foreach (ShatterCube cube in cubes)
            {
                if (mover.IsInsideBlock(cube.Position) == false)
                    free.Add(cube);
            }

            return free;
        }

        /// <remarks>Каждый кубик собирается единичным в нуле: его вершины — смещения углов от центра.</remarks>
        private static Mesh BuildMesh(List<ShatterCube> cubes)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(cubes.Count);

            foreach (ShatterCube cube in cubes)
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

            // Цвет уже в вершинах: тонировка материала тела не должна перекрасить кубики.
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            properties.SetColor(TintId, Color.white);
            renderer.SetPropertyBlock(properties);

            return root;
        }

        /// <remarks>Съёживается кубик к своему низу: лежащий остаётся на блоке, а не повисает над ним.</remarks>
        private void WriteVertices()
        {
            for (int index = 0; index < _cubes.Count; index++)
            {
                float size = _visual.CubeSize * ScaleOf(index);
                float sinking = (_visual.CubeSize - size) * HALF;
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

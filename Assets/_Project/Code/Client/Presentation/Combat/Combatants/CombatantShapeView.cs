#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Общий меш цветных рёбер; формы видны сквозь модель и геометрию мира.</summary>
    public sealed class CombatantShapeView : MonoBehaviour
    {
        private const string OBJECT_NAME = "CombatantShapes";
        private const int BUFFER_CAPACITY = 4096;
        private const float HALF_LINE_WIDTH = 0.006f;
        private const float VERTICAL_SHARE = 0.9f;
        private const int OVERLAY_QUEUE = 4000;
        private const int QUAD_CORNERS = 4;

        private static readonly int _depthTestId = Shader.PropertyToID("_ZTest");

        private readonly List<Vector3> _vertices = new List<Vector3>(BUFFER_CAPACITY);
        private readonly List<Color32> _colors = new List<Color32>(BUFFER_CAPACITY);
        private readonly List<int> _triangles = new List<int>(BUFFER_CAPACITY);

        private Mesh _mesh;
        private Material _material;
        private MeshRenderer _renderer;

        /// <remarks>Процедурное отображение не требует ассета или компонента в игровой сцене.</remarks>
        public static CombatantShapeView Create(Material material)
        {
            GameObject instance = new GameObject(OBJECT_NAME);
            CombatantShapeView view = instance.AddComponent<CombatantShapeView>();
            view._mesh = new Mesh { name = OBJECT_NAME, indexFormat = IndexFormat.UInt32 };
            view._mesh.MarkDynamic();
            view._material = new Material(material) { name = OBJECT_NAME, renderQueue = OVERLAY_QUEUE };
            view._material.SetInt(_depthTestId, (int)CompareFunction.Always);
            instance.AddComponent<MeshFilter>().sharedMesh = view._mesh;
            view._renderer = instance.AddComponent<MeshRenderer>();
            view._renderer.sharedMaterial = view._material;
            view._renderer.shadowCastingMode = ShadowCastingMode.Off;
            view._renderer.receiveShadows = false;
            view._renderer.enabled = false;

#if UNITY_EDITOR
            // В Scene View нужны точные формы тика, а не второй рисунок у сглаженной модели.
            UnityEditor.SceneVisibilityManager.instance.Hide(instance, false);
#endif

            return view;
        }

        public void Show(IReadOnlyList<CombatantShapeLines.Line> lines)
        {
            if (_renderer == null)
                return;

            _vertices.Clear();
            _colors.Clear();
            _triangles.Clear();

            foreach (CombatantShapeLines.Line line in lines)
            {
                Vector3 direction = (line.End - line.Start).normalized;
                Vector3 reference = Mathf.Abs(direction.y) < VERTICAL_SHARE ? Vector3.up : Vector3.right;
                Vector3 firstSide = Vector3.Cross(direction, reference).normalized * HALF_LINE_WIDTH;
                Vector3 secondSide = Vector3.Cross(direction, firstSide).normalized * HALF_LINE_WIDTH;
                AddRibbon(line, firstSide);
                AddRibbon(line, secondSide);
            }

            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.SetTriangles(_triangles, 0);
            _mesh.RecalculateBounds();
            _renderer.enabled = lines.Count > 0;
        }

        public void Hide()
        {
            if (_renderer != null)
                _renderer.enabled = false;
        }

        private void AddRibbon(CombatantShapeLines.Line line, Vector3 halfWidth)
        {
            int first = _vertices.Count;
            _vertices.Add(line.Start - halfWidth);
            _vertices.Add(line.Start + halfWidth);
            _vertices.Add(line.End + halfWidth);
            _vertices.Add(line.End - halfWidth);

            for (int corner = 0; corner < QUAD_CORNERS; corner++)
                _colors.Add(line.Color);

            _triangles.Add(first);
            _triangles.Add(first + 1);
            _triangles.Add(first + 2);
            _triangles.Add(first);
            _triangles.Add(first + 2);
            _triangles.Add(first + 3);
        }

        private void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);

            if (_material != null)
                Destroy(_material);
        }
    }
}
#endif

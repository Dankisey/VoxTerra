#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;

namespace _Project.Code.Client.Presentation.WorldDebug
{
    /// <summary>Одна цветная сетка: золотые края чанка, оранжевые половины, голубые деления по восемь блоков.</summary>
    public sealed class ChunkBoundaryView : MonoBehaviour
    {
        private const string OBJECT_NAME = "ChunkBoundaries";
        private const int AXIS_COUNT = 3;
        private const int SIDE_COUNT = 2;
        private const int GRID_PARTS = 4;
        private const float EDGE_WIDTH = 0.065f;
        private const float MIDDLE_WIDTH = 0.045f;
        private const float GRID_WIDTH = 0.025f;

        private static readonly Color32 _edgeColor = new(255, 223, 74, 255);
        private static readonly Color32 _middleColor = new(255, 126, 66, 240);
        private static readonly Color32 _gridColor = new(76, 210, 255, 210);

        private Mesh _mesh;
        private MeshRenderer _renderer;
        private bool _hasGrid = true;

        /// <remarks>Фабрика создаёт только косметическое вью, как остальные отладочные панели.</remarks>
        public static ChunkBoundaryView Create(Material material)
        {
            GameObject instance = new(OBJECT_NAME);
            ChunkBoundaryView view = instance.AddComponent<ChunkBoundaryView>();
            instance.AddComponent<MeshFilter>();
            view._renderer = instance.AddComponent<MeshRenderer>();
            view._renderer.sharedMaterial = material;
            view._renderer.shadowCastingMode = ShadowCastingMode.Off;
            view._renderer.receiveShadows = false;
            view._renderer.enabled = false;

            return view;
        }

        public ChunkBoundaryView WithGrid(bool hasGrid)
        {
            _hasGrid = hasGrid;

            return this;
        }

        public ChunkBoundaryView WithColor(Color color)
        {
            MaterialPropertyBlock properties = new();
            properties.SetColor("_Tint", color);
            _renderer.SetPropertyBlock(properties);

            return this;
        }

        public void Show(int3 chunk)
        {
            ShowBounds(chunk, chunk);
        }

        /// <summary>Включительные границы в чанках; верхняя мировая грань — начало следующего чанка.</summary>
        public void ShowBounds(int3 minChunk, int3 maxChunk)
        {
            if (_mesh == null)
            {
                _mesh = BuildMesh();
                GetComponent<MeshFilter>().sharedMesh = _mesh;
            }

            transform.position = (Vector3)(float3)ChunkCoordinates.ToWorldOrigin(minChunk);
            transform.localScale = (Vector3)(float3)(maxChunk - minChunk + 1);
            _renderer.enabled = true;
        }

        public void Hide()
        {
            _renderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
                Destroy(_mesh);
        }

        /// <remarks>Две перекрещённые полосы дают толщину линии при взгляде с любой стороны; меш строится один раз.</remarks>
        private Mesh BuildMesh()
        {
            List<Vector3> vertices = new();
            List<Color32> colors = new();
            List<int> triangles = new();
            AddEdges(vertices, colors, triangles);

            if (_hasGrid)
                AddGrid(vertices, colors, triangles);

            Mesh mesh = new() { name = OBJECT_NAME };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        private void AddEdges(List<Vector3> vertices, List<Color32> colors, List<int> triangles)
        {
            for (int axis = 0; axis < AXIS_COUNT; axis++)
            {
                int firstSideAxis = (axis + 1) % AXIS_COUNT;
                int secondSideAxis = (axis + 2) % AXIS_COUNT;

                for (int firstSide = 0; firstSide < SIDE_COUNT; firstSide++)
                {
                    for (int secondSide = 0; secondSide < SIDE_COUNT; secondSide++)
                    {
                        Vector3 start = Vector3.zero;
                        start[firstSideAxis] = firstSide * WorldConstants.CHUNK_SIZE;
                        start[secondSideAxis] = secondSide * WorldConstants.CHUNK_SIZE;
                        Color32 color = _hasGrid ? _edgeColor : (Color32)Color.white;
                        AddLine(start, axis, EDGE_WIDTH, color, vertices, colors, triangles);
                    }
                }
            }
        }

        private void AddGrid(List<Vector3> vertices, List<Color32> colors, List<int> triangles)
        {
            for (int normalAxis = 0; normalAxis < AXIS_COUNT; normalAxis++)
            {
                for (int side = 0; side < SIDE_COUNT; side++)
                {
                    for (int offset = 1; offset < AXIS_COUNT; offset++)
                        AddFaceGrid(normalAxis, side, offset, vertices, colors, triangles);
                }
            }
        }

        private void AddFaceGrid(int normalAxis, int side, int offset, List<Vector3> vertices, List<Color32> colors, List<int> triangles)
        {
            int lineAxis = (normalAxis + offset) % AXIS_COUNT;
            int otherAxis = AXIS_COUNT - normalAxis - lineAxis;
            int spacing = WorldConstants.CHUNK_SIZE / GRID_PARTS;

            for (int division = 1; division < GRID_PARTS; division++)
            {
                Vector3 start = Vector3.zero;
                start[normalAxis] = side * WorldConstants.CHUNK_SIZE;
                start[otherAxis] = division * spacing;
                bool isMiddle = division == GRID_PARTS / 2;
                float width = isMiddle ? MIDDLE_WIDTH : GRID_WIDTH;
                Color32 color = isMiddle ? _middleColor : _gridColor;
                AddLine(start, lineAxis, width, color, vertices, colors, triangles);
            }
        }

        private void AddLine(Vector3 start, int axis, float width, Color32 color, List<Vector3> vertices, List<Color32> colors, List<int> triangles)
        {
            Vector3 end = start;
            end[axis] = WorldConstants.CHUNK_SIZE;

            for (int offset = 1; offset < AXIS_COUNT; offset++)
            {
                Vector3 halfWidth = Vector3.zero;
                halfWidth[(axis + offset) % AXIS_COUNT] = width * 0.5f;
                int first = vertices.Count;
                vertices.Add(start - halfWidth);
                vertices.Add(start + halfWidth);
                vertices.Add(end + halfWidth);
                vertices.Add(end - halfWidth);

                for (int corner = 0; corner < GRID_PARTS; corner++)
                    colors.Add(color);

                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 3);
            }
        }
    }
}
#endif

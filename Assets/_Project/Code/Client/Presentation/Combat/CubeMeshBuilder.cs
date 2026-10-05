using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Складывает кубики в один меш: у каждой грани свои четыре вершины.</summary>
    /// <remarks>
    /// Общие вершины несли бы усреднённую нормаль, и кубик перестал бы читаться кубиком.
    /// </remarks>
    public sealed class CubeMeshBuilder
    {
        private const int FACE_CORNERS = 4;
        private const int FACE_INDICES = 6;
        private const float HALF = 0.5f;

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back
        };

        private readonly List<Vector3> _vertices;
        private readonly List<Vector3> _normals;
        private readonly List<Color> _colors;
        private readonly List<int> _indices;

        public CubeMeshBuilder(int cubeCount)
        {
            int vertexCount = cubeCount * FaceNormals.Length * FACE_CORNERS;
            int indexCount = cubeCount * FaceNormals.Length * FACE_INDICES;

            _vertices = new List<Vector3>(vertexCount);
            _normals = new List<Vector3>(vertexCount);
            _colors = new List<Color>(vertexCount);
            _indices = new List<int>(indexCount);
        }

        public void AddCube(Vector3 center, float size, Color color)
        {
            AddBox(center, Vector3.one * size, color);
        }

        /// <summary>Брусок со своими размерами по осям: доска, рейка, полотно.</summary>
        public void AddBox(Vector3 center, Vector3 size, Color color)
        {
            Vector3 half = size * HALF;

            foreach (Vector3 normal in FaceNormals)
                AddFace(center, normal, half, color);
        }

        public Mesh Build(string name)
        {
            Mesh mesh = new Mesh
            {
                name = name
            };

            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_indices, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        private void AddFace(Vector3 center, Vector3 normal, Vector3 half, Color color)
        {
            bool isHorizontal = normal == Vector3.up || normal == Vector3.down;
            Vector3 right = isHorizontal ? Vector3.right : Vector3.up;
            Vector3 up = Vector3.Cross(normal, right);
            int first = _vertices.Count;

            _vertices.Add(center + Vector3.Scale(normal - right - up, half));
            _vertices.Add(center + Vector3.Scale(normal + right - up, half));
            _vertices.Add(center + Vector3.Scale(normal + right + up, half));
            _vertices.Add(center + Vector3.Scale(normal - right + up, half));

            for (int corner = 0; corner < FACE_CORNERS; corner++)
            {
                _normals.Add(normal);
                _colors.Add(color);
            }

            _indices.Add(first);
            _indices.Add(first + 1);
            _indices.Add(first + 2);
            _indices.Add(first);
            _indices.Add(first + 2);
            _indices.Add(first + 3);
        }
    }
}

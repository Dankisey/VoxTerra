using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Projectiles
{
    /// <summary>Где отрезок пересекает поверхность меша в его нынешней позе: расстояния от начала, по возрастанию.</summary>
    /// <remarks>
    /// Без коллайдеров: PhysX на телах не нужен, а отрезок спрашивают один раз на застрявший снаряд — перебора
    /// хватает. Треугольники учитываются с обеих сторон, поэтому у замкнутого меша при начале снаружи пересечения
    /// чередуются: вход, выход.
    /// </remarks>
    public sealed class MeshLineCaster
    {
        private const int TRIANGLE_CORNERS = 3;

        private const float PARALLEL_DETERMINANT_LIMIT = 1e-12f;

        /// <summary>Ребро между двумя треугольниками грани даёт два пересечения в одном месте.</summary>
        private const float SAME_PLACE_DISTANCE = 0.0001f;

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        /// <param name="direction">Единичное направление отрезка в мире.</param>
        /// <param name="crossings">Очищается; получает расстояния от <paramref name="start"/> в метрах мира.</param>
        public void FindCrossings(MeshFilter filter, Vector3 start, Vector3 direction, float length, List<float> crossings)
        {
            crossings.Clear();
            AddCrossings(filter, start, direction * length, length, crossings);
            crossings.Sort();
            RemoveRepeats(crossings);
        }

        /// <remarks>
        /// Отрезок переводится в оси меша целиком, вместе с длиной: доля пути по нему одна в любых осях,
        /// поэтому масштаб и растяжение части (цельный торс тянется по длине) не искажают расстояние.
        /// </remarks>
        private void AddCrossings(MeshFilter filter, Vector3 start, Vector3 segment, float length, List<float> crossings)
        {
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            bool canRead = mesh != null && mesh.isReadable;

            if (canRead == false)
                return;

            Matrix4x4 toLocal = filter.transform.worldToLocalMatrix;
            Vector3 localStart = toLocal.MultiplyPoint3x4(start);
            Vector3 localSegment = toLocal.MultiplyVector(segment);
            mesh.GetVertices(_vertices);

            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                if (mesh.GetTopology(subMesh) != MeshTopology.Triangles)
                    continue;

                mesh.GetTriangles(_triangles, subMesh);

                for (int corner = 0; corner + TRIANGLE_CORNERS <= _triangles.Count; corner += TRIANGLE_CORNERS)
                {
                    Vector3 first = _vertices[_triangles[corner]];
                    Vector3 second = _vertices[_triangles[corner + 1]];
                    Vector3 third = _vertices[_triangles[corner + 2]];

                    if (TryCross(localStart, localSegment, first, second, third, out float share))
                        crossings.Add(share * length);
                }
            }
        }

        /// <summary>Möller–Trumbore, с обеих сторон треугольника.</summary>
        private static bool TryCross(Vector3 start, Vector3 segment, Vector3 first, Vector3 second, Vector3 third, out float share)
        {
            share = 0f;
            Vector3 firstEdge = second - first;
            Vector3 secondEdge = third - first;
            Vector3 across = Vector3.Cross(segment, secondEdge);
            float determinant = Vector3.Dot(firstEdge, across);

            if (Mathf.Abs(determinant) < PARALLEL_DETERMINANT_LIMIT)
                return false;

            float inverse = 1f / determinant;
            Vector3 fromCorner = start - first;
            float firstWeight = Vector3.Dot(fromCorner, across) * inverse;

            if (firstWeight < 0f || firstWeight > 1f)
                return false;

            Vector3 side = Vector3.Cross(fromCorner, firstEdge);
            float secondWeight = Vector3.Dot(segment, side) * inverse;

            if (secondWeight < 0f || firstWeight + secondWeight > 1f)
                return false;

            share = Vector3.Dot(secondEdge, side) * inverse;

            return share >= 0f && share <= 1f;
        }

        private static void RemoveRepeats(List<float> crossings)
        {
            int kept = 0;

            for (int index = 0; index < crossings.Count; index++)
            {
                bool isRepeat = kept > 0 && crossings[index] - crossings[kept - 1] <= SAME_PLACE_DISTANCE;

                if (isRepeat)
                    continue;

                crossings[kept] = crossings[index];
                kept++;
            }

            crossings.RemoveRange(kept, crossings.Count - kept);
        }
    }
}

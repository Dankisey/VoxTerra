using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Scatter;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Death
{
    /// <summary>Превращает видимые части тела в кубики: точки на их поверхности, цвет частей и разлёт от середины тела.</summary>
    /// <remarks>
    /// Каналы бросков точки не пересекаются с каналами запуска <see cref="ScatterLaunch"/>.
    /// Точки берутся по площади граней, а не по вершинам: у воксельного меша вершины стоят в углах граней,
    /// и кубики сбивались бы в рёбра. Участвуют видимые меши с материалом тела: в том числе оружие и планер;
    /// оболочки обводки и части с чужим материалом не рассыпаются.
    /// </remarks>
    public sealed class BodyShatterer
    {
        private const int TRIANGLE_CORNERS = 3;
        private const int MIN_CUBES = 1;
        private const float HALF = 0.5f;

        private const int TRIANGLE_CHANNEL = 1;
        private const int FIRST_SIDE_CHANNEL = 2;
        private const int SECOND_SIDE_CHANNEL = 3;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<SurfaceTriangle> _surface = new List<SurfaceTriangle>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        private float _totalArea;
        private Vector3 _weightedCenter;

        public void Shatter(
            IReadOnlyList<MeshRenderer> parts,
            Material bodyMaterial,
            DeathShatterVisual visual,
            float bodyScale,
            uint seed,
            List<ScatterCube> cubes
        )
        {
            cubes.Clear();
            _surface.Clear();
            _totalArea = 0f;
            _weightedCenter = Vector3.zero;

            foreach (MeshRenderer part in parts)
            {
                if (IsShattered(part, bodyMaterial))
                    AddSurface(part);
            }

            bool hasSurface = _surface.Count > 0 && _totalArea > 0f;

            if (hasSurface == false)
                return;

            Vector3 center = _weightedCenter / _totalArea;
            int count = CubeCountFor(_totalArea, visual, bodyScale);
            float cubeSize = visual.CubeSize * bodyScale;

            for (int index = 0; index < count; index++)
                cubes.Add(CubeAt(index, seed, center, cubeSize, visual));
        }

        /// <remarks>Предел растёт с телом вместе с кубиком: иначе большое тело рассыпалось бы не гуще мелкого.</remarks>
        private static int CubeCountFor(float area, DeathShatterVisual visual, float bodyScale)
        {
            int wanted = Mathf.CeilToInt(area * visual.CubesPerSquareMeter);
            int limit = Mathf.RoundToInt(visual.MaxCubes * bodyScale);

            return Mathf.Clamp(wanted, MIN_CUBES, limit);
        }

        private static bool IsShattered(MeshRenderer part, Material bodyMaterial)
        {
            bool isDrawn = part != null
                && part.enabled
                && part.forceRenderingOff == false
                && part.gameObject.activeInHierarchy;

            if (isDrawn == false || part.sharedMaterial != bodyMaterial)
                return false;

            bool hasMesh = part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null;

            return hasMesh && filter.sharedMesh.isReadable;
        }

        private void AddSurface(MeshRenderer part)
        {
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            mesh.GetVertices(_vertices);
            mesh.GetColors(_colors);
            mesh.GetTriangles(_triangles, 0);

            Matrix4x4 toWorld = part.localToWorldMatrix;
            Color tint = TintOf(part);
            bool hasColors = _colors.Count == _vertices.Count;

            for (int corner = 0; corner + TRIANGLE_CORNERS <= _triangles.Count; corner += TRIANGLE_CORNERS)
            {
                int firstIndex = _triangles[corner];
                Vector3 first = toWorld.MultiplyPoint3x4(_vertices[firstIndex]);
                Vector3 second = toWorld.MultiplyPoint3x4(_vertices[_triangles[corner + 1]]);
                Vector3 third = toWorld.MultiplyPoint3x4(_vertices[_triangles[corner + 2]]);
                Vector3 cross = Vector3.Cross(second - first, third - first);
                float area = cross.magnitude * HALF;

                if (area <= 0f)
                    continue;

                Color vertexColor = hasColors ? _colors[firstIndex] : Color.white;
                Color color = new Color(vertexColor.r * tint.r, vertexColor.g * tint.g, vertexColor.b * tint.b, 1f);
                Vector3 centroid = (first + second + third) / TRIANGLE_CORNERS;

                _totalArea += area;
                _weightedCenter += centroid * area;
                _surface.Add(new SurfaceTriangle(first, second, third, cross.normalized, color, _totalArea));
            }
        }

        private Color TintOf(MeshRenderer part)
        {
            part.GetPropertyBlock(_properties);

            if (_properties.HasColor(TintId))
                return _properties.GetColor(TintId);

            Material material = part.sharedMaterial;
            bool hasMaterialTint = material != null && material.HasColor(TintId);

            return hasMaterialTint ? material.GetColor(TintId) : Color.white;
        }

        private ScatterCube CubeAt(int index, uint seed, Vector3 center, float cubeSize, DeathShatterVisual visual)
        {
            SurfaceTriangle triangle = TriangleAt(SeededFraction.Of(seed, index, TRIANGLE_CHANNEL) * _totalArea);
            Vector3 surfacePoint = PointOn(triangle, SeededFraction.Of(seed, index, FIRST_SIDE_CHANNEL), SeededFraction.Of(seed, index, SECOND_SIDE_CHANNEL));
            // Центр на полкубика внутрь: кубик лежит в толще тела, а не торчит из грани.
            Vector3 position = surfacePoint - triangle.Normal * (cubeSize * HALF);

            return new ScatterCube
            {
                Position = position,
                Size = cubeSize,
                Velocity = ScatterLaunch.VelocityOf(position, center, seed, index, visual.Motion),
                Color = triangle.Color,
                LifetimeSeconds = ScatterLaunch.LifetimeOf(seed, index, visual.Motion)
            };
        }

        /// <remarks>Поиск по доле площади: большие грани получают больше кубиков.</remarks>
        private SurfaceTriangle TriangleAt(float areaPoint)
        {
            int low = 0;
            int high = _surface.Count - 1;

            while (low < high)
            {
                int middle = (low + high) / 2;

                if (_surface[middle].AreaUpTo < areaPoint)
                    low = middle + 1;
                else
                    high = middle;
            }

            return _surface[low];
        }

        /// <remarks>Две доли, отражённые за диагональ, дают равномерную точку внутри треугольника.</remarks>
        private static Vector3 PointOn(SurfaceTriangle triangle, float firstShare, float secondShare)
        {
            bool isPastDiagonal = firstShare + secondShare > 1f;

            if (isPastDiagonal)
            {
                firstShare = 1f - firstShare;
                secondShare = 1f - secondShare;
            }

            return triangle.First
                + (triangle.Second - triangle.First) * firstShare
                + (triangle.Third - triangle.First) * secondShare;
        }

        private readonly struct SurfaceTriangle
        {
            public readonly Vector3 First;
            public readonly Vector3 Second;
            public readonly Vector3 Third;
            public readonly Vector3 Normal;
            public readonly Color Color;

            /// <summary>Площадь этого и всех предыдущих треугольников.</summary>
            public readonly float AreaUpTo;

            public SurfaceTriangle(Vector3 first, Vector3 second, Vector3 third, Vector3 normal, Color color, float areaUpTo)
            {
                First = first;
                Second = second;
                Third = third;
                Normal = normal;
                Color = color;
                AreaUpTo = areaUpTo;
            }
        }
    }
}

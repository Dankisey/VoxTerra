using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Превращает видимые части тела в кубики: точки на их поверхности, цвет частей и разлёт от середины тела.</summary>
    /// <remarks>
    /// Точки берутся равномерно по площади граней, а не по вершинам: у воксельного меша вершины стоят
    /// в углах граней, и кубики сбивались бы в рёбра. Цвет — цвет вершины, умноженный на тонировку
    /// части, ровно как его считает материал тела, поэтому кубики того же цвета, что тело.
    /// Части с чужим материалом — обводка, тетива, следы — цвет считают иначе и не участвуют.
    /// Случайность — целочисленный хэш от зерна: одно и то же зерно даёт одну и ту же россыпь.
    /// </remarks>
    public sealed class BodyShatterer
    {
        private const int TRIANGLE_CORNERS = 3;
        private const int MIN_CUBES = 1;
        private const float HALF = 0.5f;
        private const float FULL_TURN = Mathf.PI * 2f;
        private const float MIN_SIDEWAYS_SQR_LENGTH = 0.0001f;

        private const int TRIANGLE_CHANNEL = 1;
        private const int FIRST_SIDE_CHANNEL = 2;
        private const int SECOND_SIDE_CHANNEL = 3;
        private const int OUTWARD_SPEED_CHANNEL = 4;
        private const int UP_SPEED_CHANNEL = 5;
        private const int LIFETIME_CHANNEL = 6;
        private const int ANGLE_CHANNEL = 7;

        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _triangles = new List<int>();
        private readonly List<SurfaceTriangle> _surface = new List<SurfaceTriangle>();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();

        private float _totalArea;
        private Vector3 _weightedCenter;

        /// <summary>Кладёт в список кубики, на которые рассыпается тело. Список очищается.</summary>
        /// <param name="parts">Отрисовщики тела; учитываются видимые и нарисованные материалом тела.</param>
        public void Shatter(IReadOnlyList<MeshRenderer> parts, Material bodyMaterial, DeathShatterVisual visual, uint seed, List<ShatterCube> cubes)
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
            int count = CubeCountFor(_totalArea, visual);

            for (int index = 0; index < count; index++)
                cubes.Add(CubeAt(index, seed, center, visual));
        }

        private static int CubeCountFor(float area, DeathShatterVisual visual)
        {
            int wanted = Mathf.CeilToInt(area * visual.CubesPerSquareMeter);

            return Mathf.Clamp(wanted, MIN_CUBES, visual.MaxCubes);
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

        /// <remarks>Тонировку часть носит в блоке свойств; без него — цвет самого материала.</remarks>
        private Color TintOf(MeshRenderer part)
        {
            part.GetPropertyBlock(_properties);

            if (_properties.HasColor(TintId))
                return _properties.GetColor(TintId);

            Material material = part.sharedMaterial;
            bool hasMaterialTint = material != null && material.HasColor(TintId);

            return hasMaterialTint ? material.GetColor(TintId) : Color.white;
        }

        private ShatterCube CubeAt(int index, uint seed, Vector3 center, DeathShatterVisual visual)
        {
            SurfaceTriangle triangle = TriangleAt(SeededFraction.Of(seed, index, TRIANGLE_CHANNEL) * _totalArea);
            Vector3 surfacePoint = PointOn(triangle, SeededFraction.Of(seed, index, FIRST_SIDE_CHANNEL), SeededFraction.Of(seed, index, SECOND_SIDE_CHANNEL));
            // Центр на полкубика внутрь: кубик лежит в толще тела, а не торчит из грани.
            Vector3 position = surfacePoint - triangle.Normal * (visual.CubeSize * HALF);
            float lifetimeShare = SeededFraction.Of(seed, index, LIFETIME_CHANNEL);

            return new ShatterCube
            {
                Position = position,
                Velocity = LaunchVelocityOf(position, center, seed, index, visual),
                Color = triangle.Color,
                LifetimeSeconds = visual.LifetimeSeconds - visual.LifetimeSpreadSeconds * lifetimeShare
            };
        }

        /// <remarks>В стороны от середины тела и вверх, а не шаром: половина шара сразу ушла бы в землю.</remarks>
        private static Vector3 LaunchVelocityOf(Vector3 position, Vector3 center, uint seed, int index, DeathShatterVisual visual)
        {
            Vector3 sideways = position - center;
            sideways.y = 0f;

            if (sideways.sqrMagnitude < MIN_SIDEWAYS_SQR_LENGTH)
            {
                float angle = SeededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
                sideways = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            }

            float outwardSpeed = Mathf.Lerp(visual.MinOutwardSpeed, visual.MaxOutwardSpeed, SeededFraction.Of(seed, index, OUTWARD_SPEED_CHANNEL));
            float upSpeed = Mathf.Lerp(visual.MinUpSpeed, visual.MaxUpSpeed, SeededFraction.Of(seed, index, UP_SPEED_CHANNEL));

            return sideways.normalized * outwardSpeed + Vector3.up * upSpeed;
        }

        /// <summary>Треугольник, на который приходится доля площади: большие грани получают больше кубиков.</summary>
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

            /// <summary>Площадь этого и всех предыдущих треугольников: по ней ищется треугольник для доли площади.</summary>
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

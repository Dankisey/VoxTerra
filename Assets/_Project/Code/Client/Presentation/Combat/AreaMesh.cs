using System.Collections.Generic;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Собирает меш боевой области из кубиков: облако дыма и кольцо ловушки.</summary>
    /// <remarks>
    /// <b>Кубики, а не цилиндр с мягким краем.</b> Мир набран вокселями, и полупрозрачный
    /// цилиндр в нём читается как чужой объект — «эффект из другой игры». Набор кубиков
    /// остаётся в языке картинки и заодно даёт объём: облако из тридцати кубиков разной яркости
    /// выглядит облаком, а не колбой.
    ///
    /// <b>Цвет области здесь не задаётся.</b> В вершины ложится только вариация яркости,
    /// а сам цвет и прозрачность приходят оттенком материала — им же область гасят на исходе
    /// срока, не пересобирая меш.
    ///
    /// Раскладка кубиков берётся из целочисленного хэша, а не из <c>Random</c>: одна и та же
    /// зона обязана выглядеть одинаково у всех, кто её видит, а зрителей у неё несколько.
    /// </remarks>
    public static class AreaMesh
    {
        private const float MIN_BRIGHTNESS = 0.55f;
        private const float MAX_BRIGHTNESS = 1f;

        /// <summary>Сколько высоты зоны занимает кольцо: оно лежит на земле, а не стоит стеной.</summary>
        private const float RING_HEIGHT_SHARE = 0.08f;

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back
        };

        /// <summary>
        /// Облако: кубики, рассыпанные по объёму зоны.
        /// </summary>
        /// <remarks>
        /// Плотнее к середине и реже к краю — так у облака появляется ядро, и оно не выглядит
        /// решёткой. Высота ограничена высотой самой зоны: дым обязан накрывать ровно то,
        /// что накрывает зона, иначе картинка врёт про механику.
        /// </remarks>
        public static Mesh Cloud(float radius, float height, float cubeSize, int cubeCount, uint seed)
        {
            List<Vector3> centers = new List<Vector3>(cubeCount);
            List<float> sizes = new List<float>(cubeCount);

            for (int index = 0; index < cubeCount; index++)
            {
                float angle = Fraction(seed, index, 1) * Mathf.PI * 2f;
                float distance = Mathf.Sqrt(Fraction(seed, index, 2)) * Mathf.Max(0f, radius - cubeSize * 0.5f);
                float level = Fraction(seed, index, 3) * Mathf.Max(0f, height - cubeSize);

                centers.Add(new Vector3(
                    Mathf.Cos(angle) * distance,
                    level + cubeSize * 0.5f,
                    Mathf.Sin(angle) * distance));
                sizes.Add(cubeSize * (0.6f + Fraction(seed, index, 4) * 0.8f));
            }

            return Build(centers, sizes, seed, "AreaCloud");
        }

        /// <summary>
        /// Кольцо: кубики по границе зоны, лежащие на земле.
        /// </summary>
        /// <remarks>
        /// Ловушке нужна именно граница, а не заливка: игрок должен видеть, куда не наступать,
        /// и видеть это сквозь собственные ноги. Заливка по площади прячет и то и другое.
        /// </remarks>
        public static Mesh Ring(float radius, float cubeSize, int cubeCount)
        {
            List<Vector3> centers = new List<Vector3>(cubeCount);
            List<float> sizes = new List<float>(cubeCount);
            float level = cubeSize * RING_HEIGHT_SHARE;

            for (int index = 0; index < cubeCount; index++)
            {
                float angle = index / (float)cubeCount * Mathf.PI * 2f;

                centers.Add(new Vector3(
                    Mathf.Cos(angle) * radius,
                    level,
                    Mathf.Sin(angle) * radius));
                sizes.Add(cubeSize);
            }

            return Build(centers, sizes, 1u, "AreaRing");
        }

        private static Mesh Build(List<Vector3> centers, List<float> sizes, uint seed, string name)
        {
            int cubeCount = centers.Count;
            List<Vector3> vertices = new List<Vector3>(cubeCount * 24);
            List<Vector3> normals = new List<Vector3>(cubeCount * 24);
            List<Color> colors = new List<Color>(cubeCount * 24);
            List<int> indices = new List<int>(cubeCount * 36);

            for (int index = 0; index < cubeCount; index++)
            {
                float brightness = Mathf.Lerp(MIN_BRIGHTNESS, MAX_BRIGHTNESS, Fraction(seed, index, 5));
                AddCube(vertices, normals, colors, indices, centers[index], sizes[index], brightness);
            }

            Mesh mesh = new Mesh
            {
                name = name
            };

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();

            return mesh;
        }

        /// <remarks>
        /// Каждая грань получает свои четыре вершины: общие вершины несли бы усреднённую
        /// нормаль, и кубик перестал бы читаться кубиком.
        /// </remarks>
        private static void AddCube(
            List<Vector3> vertices,
            List<Vector3> normals,
            List<Color> colors,
            List<int> indices,
            Vector3 center,
            float size,
            float brightness)
        {
            float half = size * 0.5f;

            for (int face = 0; face < FaceNormals.Length; face++)
            {
                Vector3 normal = FaceNormals[face];
                Vector3 right = normal == Vector3.up || normal == Vector3.down ? Vector3.right : Vector3.up;
                Vector3 up = Vector3.Cross(normal, right);
                int first = vertices.Count;

                vertices.Add(center + (normal - right - up) * half);
                vertices.Add(center + (normal + right - up) * half);
                vertices.Add(center + (normal + right + up) * half);
                vertices.Add(center + (normal - right + up) * half);

                Color color = new Color(brightness, brightness, brightness, 1f);

                for (int corner = 0; corner < 4; corner++)
                {
                    normals.Add(normal);
                    colors.Add(color);
                }

                indices.Add(first);
                indices.Add(first + 1);
                indices.Add(first + 2);
                indices.Add(first);
                indices.Add(first + 2);
                indices.Add(first + 3);
            }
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

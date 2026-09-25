using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Один кубик искры. Одна и та же модель разлетается во все стороны.</summary>
    /// <remarks>
    /// Отдельно от <see cref="AreaMesh"/> потому, что там кубики <b>запечены</b> в один меш
    /// облака или кольца: область стоит на месте целиком. Искра движется сама, поэтому кубик
    /// нужен один, а возят его трансформы.
    ///
    /// Цвет в вершины не кладётся: он приходит оттенком материала, им же искра и гаснет.
    /// </remarks>
    public static class SparkMesh
    {
        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back
        };

        /// <summary>Кубик с пивотом в середине и заданной стороной.</summary>
        public static Mesh Cube(float size)
        {
            Vector3[] vertices = new Vector3[FaceNormals.Length * 4];
            Vector3[] normals = new Vector3[FaceNormals.Length * 4];
            Color[] colors = new Color[FaceNormals.Length * 4];
            int[] indices = new int[FaceNormals.Length * 6];
            float half = size * 0.5f;

            for (int face = 0; face < FaceNormals.Length; face++)
            {
                Vector3 normal = FaceNormals[face];
                Vector3 right = normal == Vector3.up || normal == Vector3.down ? Vector3.right : Vector3.up;
                Vector3 up = Vector3.Cross(normal, right);
                int first = face * 4;

                vertices[first] = (normal - right - up) * half;
                vertices[first + 1] = (normal + right - up) * half;
                vertices[first + 2] = (normal + right + up) * half;
                vertices[first + 3] = (normal - right + up) * half;

                for (int corner = 0; corner < 4; corner++)
                {
                    normals[first + corner] = normal;
                    colors[first + corner] = Color.white;
                }

                int index = face * 6;
                indices[index] = first;
                indices[index + 1] = first + 1;
                indices[index + 2] = first + 2;
                indices[index + 3] = first;
                indices[index + 4] = first + 2;
                indices[index + 5] = first + 3;
            }

            Mesh mesh = new Mesh
            {
                name = "Spark"
            };

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colors;
            mesh.triangles = indices;
            mesh.RecalculateBounds();

            return mesh;
        }
    }
}

using _Project.Code.Client.Presentation.Combat.Zones;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    /// <summary>Один кубик искры с пивотом в середине.</summary>
    /// <remarks>
    /// В отличие от <see cref="AreaMesh"/>, кубики не запекаются в общий меш: каждая искра летит
    /// своей дугой, поэтому меш один, а возят его трансформы. Цвет приходит оттенком материала.
    /// </remarks>
    public static class SparkMesh
    {
        private const int CUBE_COUNT = 1;

        public static Mesh Cube(float size)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(CUBE_COUNT);
            builder.AddCube(Vector3.zero, size, Color.white);

            return builder.Build("Spark");
        }
    }
}

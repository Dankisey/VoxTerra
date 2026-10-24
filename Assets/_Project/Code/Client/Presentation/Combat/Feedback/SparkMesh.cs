using _Project.Code.Client.Presentation.Combat.Zones;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Feedback
{
    public sealed class SparkMesh
    {
        private const int CUBE_COUNT = 1;

        public Mesh Cube(float size)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(CUBE_COUNT);
            builder.AddCube(Vector3.zero, size, Color.white);

            return builder.Build("Spark");
        }
    }
}

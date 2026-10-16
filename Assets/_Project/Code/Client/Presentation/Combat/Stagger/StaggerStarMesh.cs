using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Маленький объёмный кубик ошеломления с тремя оттенками золотых граней.</summary>
    public static class StaggerStarMesh
    {
        private const int SINGLE_CUBE = 1;

        public static Mesh Build(StaggerStarsVisual visual)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(SINGLE_CUBE);
            builder.AddCube(Vector3.zero, visual.CubeSize, visual.MainColor);
            Mesh mesh = builder.Build("StaggerGoldCube");
            Vector3[] normals = mesh.normals;
            Color[] colors = mesh.colors;

            for (int index = 0; index < normals.Length; index++)
                colors[index] = ColorOf(normals[index], visual);

            mesh.colors = colors;

            return mesh;
        }

        private static Color ColorOf(Vector3 normal, StaggerStarsVisual visual)
        {
            bool isBright = normal == Vector3.up || normal == Vector3.right;
            bool isDark = normal == Vector3.down || normal == Vector3.left;

            if (isBright)
                return visual.HighlightColor;

            if (isDark)
                return visual.ShadowColor;

            return visual.MainColor;
        }
    }
}

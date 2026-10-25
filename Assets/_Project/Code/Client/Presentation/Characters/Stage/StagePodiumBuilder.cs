using _Project.Code.Client.Presentation.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Stage
{
    public sealed class StagePodiumBuilder
    {
        private const string MESH_NAME = "Stage Podium";
        private const int CHECKER_PERIOD = 2;
        private const float HALF = 0.5f;

        public Mesh Build(CharacterStageSettings settings)
        {
            int radius = settings.RadiusInBlocks;
            int side = radius * 2 + 1;
            float size = settings.BlockSize;
            CubeMeshBuilder cubes = new CubeMeshBuilder(side * side);

            for (int x = -radius; x <= radius; x++)
            {
                for (int z = -radius; z <= radius; z++)
                {
                    bool isInside = x * x + z * z <= radius * radius;

                    if (isInside == false)
                        continue;

                    bool isFirstColor = (x + z) % CHECKER_PERIOD == 0;
                    Color color = isFirstColor ? settings.TopColor : settings.SecondTopColor;
                    Vector3 center = new Vector3(x * size, -size * HALF, z * size);
                    cubes.AddCube(center, size, color);
                }
            }

            return cubes.Build(MESH_NAME);
        }
    }
}

using UnityEngine;
using _Project.Code.Client.Presentation.Combat;

namespace _Project.Code.Client.Presentation.Combat.Zones
{
    public sealed class AreaMesh
    {
        private const float MIN_BRIGHTNESS = 0.55f;
        private const float MAX_BRIGHTNESS = 1f;
        private const float MIN_CLOUD_CUBE_SCALE = 0.6f;
        private const float CLOUD_CUBE_SCALE_SPREAD = 0.8f;
        private const float HALF = 0.5f;
        private const float FULL_TURN = Mathf.PI * 2f;
        private const uint RING_SEED = 1u;

        private const float RING_LIFT_SHARE_OF_CUBE = 0.08f;
        private const float TILE_THICKNESS_SHARE = 0.1f;
        private const float TILE_FILL_SHARE = 0.85f;
        private const uint DISC_SEED = 2u;

        private const int ANGLE_CHANNEL = 1;
        private const int DISTANCE_CHANNEL = 2;
        private const int LEVEL_CHANNEL = 3;
        private const int SIZE_CHANNEL = 4;
        private const int BRIGHTNESS_CHANNEL = 5;
        private readonly SeededFraction _seededFraction;

        public AreaMesh(SeededFraction seededFractionDependency)
        {
            _seededFraction = seededFractionDependency;
        }

        public Mesh Cloud(float radius, float height, float cubeSize, int cubeCount, uint seed)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(cubeCount);
            float halfCube = cubeSize * HALF;
            float maxDistance = Mathf.Max(0f, radius - halfCube);
            float maxLevel = Mathf.Max(0f, height - cubeSize);

            for (int index = 0; index < cubeCount; index++)
            {
                float angle = _seededFraction.Of(seed, index, ANGLE_CHANNEL) * FULL_TURN;
                float distance = Mathf.Sqrt(_seededFraction.Of(seed, index, DISTANCE_CHANNEL)) * maxDistance;
                float level = _seededFraction.Of(seed, index, LEVEL_CHANNEL) * maxLevel;
                float scale = MIN_CLOUD_CUBE_SCALE + _seededFraction.Of(seed, index, SIZE_CHANNEL) * CLOUD_CUBE_SCALE_SPREAD;

                Vector3 center = new Vector3(
                    Mathf.Cos(angle) * distance,
                    level + halfCube,
                    Mathf.Sin(angle) * distance
                );

                builder.AddCube(center, cubeSize * scale, ShadeOf(seed, index));
            }

            return builder.Build("AreaCloud");
        }

        public Mesh Ring(float radius, float cubeSize, int cubeCount)
        {
            CubeMeshBuilder builder = new CubeMeshBuilder(cubeCount);
            float level = cubeSize * RING_LIFT_SHARE_OF_CUBE;

            for (int index = 0; index < cubeCount; index++)
            {
                float angle = index / (float)cubeCount * FULL_TURN;

                Vector3 center = new Vector3(
                    Mathf.Cos(angle) * radius,
                    level,
                    Mathf.Sin(angle) * radius
                );

                builder.AddCube(center, cubeSize, ShadeOf(RING_SEED, index));
            }

            return builder.Build("AreaRing");
        }

        public Mesh Disc(float radius, float tileSize)
        {
            int tilesAcross = Mathf.Max(1, Mathf.FloorToInt(radius * 2f / tileSize));
            float start = -tilesAcross * tileSize * HALF + tileSize * HALF;
            float thickness = tileSize * TILE_THICKNESS_SHARE;
            Vector3 tile = new Vector3(tileSize * TILE_FILL_SHARE, thickness, tileSize * TILE_FILL_SHARE);
            CubeMeshBuilder builder = new CubeMeshBuilder(tilesAcross * tilesAcross);
            int index = 0;

            for (int row = 0; row < tilesAcross; row++)
            {
                for (int column = 0; column < tilesAcross; column++)
                {
                    Vector3 center = new Vector3(start + column * tileSize, thickness * HALF, start + row * tileSize);
                    Vector2 farCorner = new Vector2(Mathf.Abs(center.x), Mathf.Abs(center.z)) + Vector2.one * (tile.x * HALF);
                    bool isInside = farCorner.magnitude <= radius;

                    if (isInside)
                        builder.AddBox(center, tile, ShadeOf(DISC_SEED, index++));
                }
            }

            return builder.Build("AreaDisc");
        }

        private Color ShadeOf(uint seed, int index)
        {
            float brightness = Mathf.Lerp(MIN_BRIGHTNESS, MAX_BRIGHTNESS, _seededFraction.Of(seed, index, BRIGHTNESS_CHANNEL));

            return new Color(brightness, brightness, brightness, 1f);
        }
    }
}

using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;

namespace _Project.Code.Server.Features.Players
{
    // Query the generator directly to avoid generating chunks just to find spawn ground.
    // The body stands on the highest column under its footprint and needs free room up to its full height.
    public sealed class SpawnPointFinder
    {
        private const int FEET_ABOVE_SURFACE = 1;
        private const float BLOCK_CENTER = 0.5f;

        private readonly WorldSeed _seed;
        private readonly SpawnSettings _settings;
        private readonly BlockProperties _blocks;

        public SpawnPointFinder(WorldSeed seed, SpawnSettings settings, BlockProperties blocks)
        {
            _seed = seed;
            _settings = settings;
            _blocks = blocks;
        }

        public float3 FindFor(int clientId, MovementBody body)
        {
            float2 origin = new float2(clientId * _settings.SpacingBetweenPlayers, 0f) + BLOCK_CENTER;
            int seaLevel = _seed.Terrain.SeaLevel;

            for (int step = 0; step < _settings.SearchSteps; step++)
            {
                float2 column = origin + SpiralOffsetOf(step) * _settings.SearchStepDistance;
                float3 feet = FeetOnSurfaceAt(column, body.Radius);
                bool isLand = feet.y > seaLevel + FEET_ABOVE_SURFACE;

                if (isLand && HasRoomFor(body, feet))
                    return feet;
            }

            return new float3(origin.x, seaLevel + FEET_ABOVE_SURFACE, origin.y);
        }

        public float3 FeetOnSurfaceAt(float2 column, float bodyRadius)
        {
            int highestSurface = int.MinValue;
            BlockArea footprint = FootprintOf(column, bodyRadius);

            for (int z = footprint.First.y; z <= footprint.Last.y; z++)
            {
                for (int x = footprint.First.x; x <= footprint.Last.x; x++)
                    highestSurface = math.max(highestSurface, SurfaceHeightAt(x, z));
            }

            return new float3(column.x, highestSurface + FEET_ABOVE_SURFACE, column.y);
        }

        private bool HasRoomFor(MovementBody body, float3 feet)
        {
            int padHeight = default(TerrainShape).TestCoursePadHeight(_seed.Value, _seed.Terrain);
            BlockArea footprint = FootprintOf(feet.xz, body.Radius);
            int lowestBlock = (int)math.floor(feet.y + MovementConstants.COLLISION_EPSILON);
            int highestBlock = (int)math.floor(feet.y + body.Height - MovementConstants.COLLISION_EPSILON);

            for (int z = footprint.First.y; z <= footprint.Last.y; z++)
            {
                for (int x = footprint.First.x; x <= footprint.Last.x; x++)
                {
                    int surfaceHeight = SurfaceHeightAt(x, z);

                    for (int y = lowestBlock; y <= highestBlock; y++)
                    {
                        int3 position = new int3(x, y, z);
                        BlockType block = default(TerrainBlockPicker).BlockAt(position, surfaceHeight, padHeight, _seed.Value, _seed.Terrain);

                        if (_blocks.IsSolid[(int)block])
                            return false;
                    }
                }
            }

            return true;
        }

        private BlockArea FootprintOf(float2 center, float bodyRadius)
        {
            float reach = bodyRadius - MovementConstants.COLLISION_EPSILON;

            return new BlockArea((int2)math.floor(center - reach), (int2)math.floor(center + reach));
        }

        private int SurfaceHeightAt(int x, int z)
        {
            return default(TerrainShape).SurfaceHeight(new float2(x, z), _seed.Value, _seed.Terrain);
        }

        private float2 SpiralOffsetOf(int step)
        {
            int x = 0;
            int z = 0;
            int stepX = 0;
            int stepZ = -1;

            for (int i = 0; i < step; i++)
            {
                bool isCorner = x == z || (x < 0 && x == -z) || (x > 0 && x == 1 - z);

                if (isCorner)
                {
                    int turned = stepX;
                    stepX = -stepZ;
                    stepZ = turned;
                }

                x += stepX;
                z += stepZ;
            }

            return new float2(x, z);
        }

        private readonly struct BlockArea
        {
            public BlockArea(int2 first, int2 last)
            {
                First = first;
                Last = last;
            }

            public int2 First { get; }
            public int2 Last { get; }
        }
    }
}

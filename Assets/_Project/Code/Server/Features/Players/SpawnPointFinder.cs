using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;

namespace _Project.Code.Server.Features.Players
{
    /// <summary>Ищет точку появления: ступни ровно на суше, а не в воздухе и не под водой.</summary>
    /// <remarks>
    /// Чанк не генерируется: высота поверхности — чистая функция координаты и сида. Если под
    /// точкой вода, поиск идёт по спирали; суши не нашлось — игрок появляется на уровне моря
    /// и выходит на берег сам.
    /// </remarks>
    public sealed class SpawnPointFinder
    {
        private const int FEET_ABOVE_SURFACE = 1;

        private readonly WorldSeed _seed;
        private readonly SpawnSettings _settings;

        public SpawnPointFinder(WorldSeed seed, SpawnSettings settings)
        {
            _seed = seed;
            _settings = settings;
        }

        public float3 FindFor(int clientId)
        {
            float2 origin = new(clientId * _settings.SpacingBetweenPlayers, 0f);
            int seaLevel = _seed.Terrain.SeaLevel;

            for (int step = 0; step < _settings.SearchSteps; step++)
            {
                float2 column = origin + SpiralOffsetOf(step) * _settings.SearchStepDistance;
                float3 feet = FeetOnSurfaceAt(column);
                bool isLand = feet.y > seaLevel + FEET_ABOVE_SURFACE;

                if (isLand)
                    return feet;
            }

            return new float3(origin.x, seaLevel + FEET_ABOVE_SURFACE, origin.y);
        }

        /// <summary>Ступни на поверхности рельефа в этой колонке, на суше или на дне.</summary>
        /// <remarks>Правок блоков ещё нет, поэтому поверхность — чистая функция координаты и сида.</remarks>
        public float3 FeetOnSurfaceAt(float2 column)
        {
            int surfaceHeight = TerrainShape.SurfaceHeight(column, _seed.Value, _seed.Terrain);

            return new float3(column.x, surfaceHeight + FEET_ABOVE_SURFACE, column.y);
        }

        /// <summary>Шаг 0 — центр, дальше квадратными кольцами наружу.</summary>
        private static float2 SpiralOffsetOf(int step)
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
    }
}

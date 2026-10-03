using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>DDA-обход воксельной сетки для камеры, прицела и снарядов.</summary>
    public static class VoxelRaycast
    {
        private const float DIRECTION_EPSILON = 0.000001f;
        private const float INFINITY = float.PositiveInfinity;

        /// <summary>Находит расстояние до первой твёрдой клетки в пределах луча.</summary>
        public static bool TryFirstSolid(IWorld world, float3 origin, float3 direction, float maxDistance, out float distance)
        {
            return TryFirstSolid(world, origin, direction, maxDistance, out distance, out _);
        }

        /// <summary>То же, что и без нормали, плюс грань, через которую луч вошёл в клетку.</summary>
        /// <param name="faceNormal">Нормаль этой грани, смотрит навстречу лучу; нулевая, если начало луча уже в твёрдой клетке.</param>
        public static bool TryFirstSolid(
            IWorld world,
            float3 origin,
            float3 direction,
            float maxDistance,
            out float distance,
            out float3 faceNormal
        )
        {
            distance = 0f;
            faceNormal = float3.zero;

            float length = math.length(direction);
            bool isRayEmpty = length <= DIRECTION_EPSILON || maxDistance < 0f;

            if (isRayEmpty)
                return false;

            float3 normalized = direction / length;
            int3 cell = (int3)math.floor(origin);

            if (world.IsSolid(cell))
                return true;

            int3 step = new int3(SignOf(normalized.x), SignOf(normalized.y), SignOf(normalized.z));
            float3 delta = new float3(DeltaOf(normalized.x), DeltaOf(normalized.y), DeltaOf(normalized.z));
            float3 next = NextBoundary(origin, cell, step, normalized);

            while (true)
            {
                int axis = NextAxis(next);
                float nextDistance = next[axis];

                if (nextDistance > maxDistance)
                    return false;

                cell[axis] += step[axis];
                distance = nextDistance;

                if (world.IsSolid(cell))
                {
                    faceNormal[axis] = -step[axis];

                    return true;
                }

                next[axis] += delta[axis];
            }
        }

        private static int SignOf(float value)
        {
            if (value > DIRECTION_EPSILON)
                return 1;

            if (value < -DIRECTION_EPSILON)
                return -1;

            return 0;
        }

        private static float DeltaOf(float value)
        {
            return math.abs(value) <= DIRECTION_EPSILON ? INFINITY : math.abs(1f / value);
        }

        private static float3 NextBoundary(float3 origin, int3 cell, int3 step, float3 direction)
        {
            return new float3(
                BoundaryDistance(origin.x, cell.x, step.x, direction.x),
                BoundaryDistance(origin.y, cell.y, step.y, direction.y),
                BoundaryDistance(origin.z, cell.z, step.z, direction.z)
            );
        }

        private static float BoundaryDistance(float origin, int cell, int step, float direction)
        {
            if (step == 0)
                return INFINITY;

            float boundary = step > 0 ? cell + 1f : cell;

            return (boundary - origin) / direction;
        }

        private static int NextAxis(float3 distances)
        {
            bool isXNearest = distances.x <= distances.y && distances.x <= distances.z;

            if (isXNearest)
                return 0;

            return distances.y <= distances.z ? 1 : 2;
        }
    }
}

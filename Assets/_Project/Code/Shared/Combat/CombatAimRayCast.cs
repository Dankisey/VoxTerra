using System.Collections.Generic;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что первым попадается лучу прицела: блок мира или чужой персонаж.</summary>
    /// <remarks>
    /// Перекрестие означает «сюда попадёт»: луч только по вокселям прошёл бы сквозь стоящего впереди
    /// игрока, и снаряд ушёл бы мимо на смещение камеры. Персонаж здесь — коробка, а не капсула:
    /// это выбор точки прицела, попадание потом считает сам снаряд.
    /// </remarks>
    public static class CombatAimRayCast
    {
        private const float MIN_DIRECTION = 0.0001f;
        private const int AXIS_COUNT = 3;

        /// <summary>Расстояние до первой преграды вдоль луча. Без преград — заданный предел.</summary>
        public static float DistanceToFirstBlocker(
            IWorld world,
            CombatAimRay ray,
            float maxDistance,
            List<GameEntity> candidates,
            uint selfNetworkId
        )
        {
            float distance = maxDistance;

            if (VoxelRaycast.TryFirstSolid(world, ray.Origin, ray.Direction, distance, out float wallDistance))
                distance = wallDistance;

            if (candidates == null)
                return distance;

            for (int index = 0; index < candidates.Count; index++)
            {
                GameEntity candidate = candidates[index];

                if (IsOtherCharacter(candidate, selfNetworkId) == false)
                    continue;

                bool isCloserBlocker = TryHitBox(ray, candidate, distance, out float hitDistance) && hitDistance < distance;

                if (isCloserBlocker)
                    distance = hitDistance;
            }

            return distance;
        }

        private static bool IsOtherCharacter(GameEntity candidate, uint selfNetworkId)
        {
            bool isCharacter = candidate != null && candidate.isEnabled && candidate.hasCapsuleShape;

            if (isCharacter == false)
                return false;

            return candidate.hasNetworkId && candidate.networkId.Value != selfNetworkId;
        }

        /// <summary>Пересечение луча с коробкой персонажа: обычный slab-тест.</summary>
        /// <remarks>
        /// Коробка растёт от ступней вверх на высоту формы и в стороны на её радиус. Луч, начавшийся
        /// внутри, засчитывается нулевым расстоянием: камера уже стоит в цели.
        /// </remarks>
        private static bool TryHitBox(CombatAimRay ray, GameEntity candidate, float maxDistance, out float distance)
        {
            distance = 0f;

            float3 feet = candidate.position.Value;
            float radius = candidate.capsuleShape.Radius;
            float3 minimum = new float3(feet.x - radius, feet.y, feet.z - radius);
            float3 maximum = new float3(feet.x + radius, feet.y + candidate.capsuleShape.Height, feet.z + radius);
            float near = 0f;
            float far = maxDistance;

            for (int axis = 0; axis < AXIS_COUNT; axis++)
            {
                float direction = ray.Direction[axis];
                float origin = ray.Origin[axis];
                bool isParallelToSlab = math.abs(direction) < MIN_DIRECTION;

                if (isParallelToSlab)
                {
                    bool isOutsideSlab = origin < minimum[axis] || origin > maximum[axis];

                    if (isOutsideSlab)
                        return false;

                    continue;
                }

                float inverse = 1f / direction;
                float entry = (minimum[axis] - origin) * inverse;
                float exit = (maximum[axis] - origin) * inverse;

                if (entry > exit)
                    (entry, exit) = (exit, entry);

                near = math.max(near, entry);
                far = math.min(far, exit);

                if (near > far)
                    return false;
            }

            distance = near;

            return true;
        }
    }
}

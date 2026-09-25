using System.Collections.Generic;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что первым попадается лучу прицела: блок мира или чужой персонаж.</summary>
    /// <remarks>
    /// <b>Перекрестие обязано означать «сюда попадёт», а не «сюда смотрит камера».</b> Луч,
    /// который видит только воксели, проходит сквозь стоящего перед тобой игрока и упирается
    /// в землю за ним; снаряд после этого летит в ту дальнюю точку и проходит мимо цели
    /// ровно на боковое смещение камеры. Поэтому луч спрашивает и про персонажей.
    ///
    /// Форма для этого — <b>коробка</b> вокруг капсулы, а не сама капсула. Это выбор точки,
    /// в которую целиться, а не проверка попадания: попадание считает сам снаряд своей
    /// капсулой, и здесь важнее простая арифметика без краевых случаев.
    /// </remarks>
    public static class CombatAimRayCast
    {
        private const float MIN_DIRECTION = 0.0001f;

        /// <summary>Расстояние до первой преграды вдоль луча. Без преград — заданный предел.</summary>
        public static float DistanceToFirstBlocker(
            IWorld world,
            CombatAimRay ray,
            float maxDistance,
            List<GameEntity> candidates,
            uint selfNetworkId)
        {
            float distance = maxDistance;

            if (VoxelRaycast.TryFirstSolid(world, ray.Origin, ray.Direction, distance, out float wallDistance))
                distance = wallDistance;

            if (candidates == null)
                return distance;

            for (int index = 0; index < candidates.Count; index++)
            {
                GameEntity candidate = candidates[index];

                if (candidate == null || candidate.isEnabled == false || candidate.hasCapsuleShape == false)
                    continue;

                if (candidate.hasNetworkId == false || candidate.networkId.Value == selfNetworkId)
                    continue;

                if (TryHitBox(ray, candidate, distance, out float hitDistance) && hitDistance < distance)
                    distance = hitDistance;
            }

            return distance;
        }

        /// <summary>Пересечение луча с коробкой персонажа: обычный slab-тест.</summary>
        /// <remarks>
        /// Позиция сущности — это ступни, поэтому коробка растёт от них вверх на высоту формы
        /// и в стороны на её радиус. Луч, начавшийся внутри коробки, засчитывается нулевым
        /// расстоянием: камера уже стоит в цели, и целиться дальше неё незачем.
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

            for (int axis = 0; axis < 3; axis++)
            {
                float direction = ray.Direction[axis];
                float origin = ray.Origin[axis];

                if (math.abs(direction) < MIN_DIRECTION)
                {
                    if (origin < minimum[axis] || origin > maximum[axis])
                        return false;

                    continue;
                }

                float inverse = 1f / direction;
                float first = (minimum[axis] - origin) * inverse;
                float second = (maximum[axis] - origin) * inverse;

                if (first > second)
                {
                    float swap = first;
                    first = second;
                    second = swap;
                }

                near = math.max(near, first);
                far = math.min(far, second);

                if (near > far)
                    return false;
            }

            distance = near;

            return true;
        }
    }
}

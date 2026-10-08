using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что попадается лучу прицела: блок мира или коробка персонажа.</summary>
    /// <remarks>
    /// Персонажей проверяет только клиент, по тому, что видит на экране, и присылает найденную
    /// точку в команде. Сервер ищет лишь блоки: своих персонажей он видит в других местах,
    /// и его точка развела бы стрелу стрелка с серверной (<c>ClaimedAimPoint</c>).
    /// </remarks>
    public static class CombatAimRayCast
    {
        private const float MIN_DIRECTION = 0.0001f;
        private const int AXIS_COUNT = 3;

        /// <summary>Расстояние до первого твёрдого блока вдоль луча. Без блоков — заданный предел.</summary>
        public static float DistanceToFirstBlock(IWorld world, CombatAimRay ray, float maxDistance)
        {
            bool hasHitBlock = VoxelRaycast.TryFirstSolid(world, ray.Origin, ray.Direction, maxDistance, out float blockDistance);

            return hasHitBlock ? blockDistance : maxDistance;
        }

        /// <summary>Пересечение луча с коробкой персонажа: обычный slab-тест.</summary>
        /// <remarks>
        /// Коробка, а не капсула: это выбор точки прицела, попадание потом считает сам снаряд.
        /// Она растёт от ступней вверх на высоту и в стороны на радиус. Луч, начавшийся внутри,
        /// засчитывается нулевым расстоянием: камера уже стоит в цели.
        /// </remarks>
        public static bool TryHitCharacterBox(
            CombatAimRay ray,
            float3 feet,
            float radius,
            float height,
            float maxDistance,
            out float distance
        )
        {
            float3 minimum = new float3(feet.x - radius, feet.y, feet.z - radius);
            float3 maximum = new float3(feet.x + radius, feet.y + height, feet.z + radius);

            return TryHitBox(ray, minimum, maximum, maxDistance, out distance);
        }

        /// <summary>Отрезок луча внутри коробки зоны, повёрнутой вокруг вертикали (<see cref="CombatHitShape.YawBox"/>).</summary>
        /// <remarks>
        /// Луч переводится в оси коробки и проходит обычный slab-тест: так прицел упирается в ту же
        /// коробку, по которой судят попадание, а не в описанную вокруг неё коробку по осям мира,
        /// у которой у повёрнутого тела пустые углы. Луч, начавшийся внутри, входит на нулевом расстоянии.
        /// </remarks>
        public static bool TryCrossYawBox(CombatAimRay ray, CombatHitShape box, float maxDistance, out float entry, out float exit)
        {
            quaternion toBox = quaternion.RotateY(-box.Yaw);
            float3 origin = math.mul(toBox, ray.Origin - box.Position);
            float3 direction = math.mul(toBox, ray.Direction);
            CombatAimRay localRay = new CombatAimRay(origin, direction);

            return TryCrossBox(localRay, -box.HalfSize, box.HalfSize, maxDistance, out entry, out exit);
        }

        /// <summary>Пересечение луча с коробкой по осям мира, заданной углами: slab-тест.</summary>
        /// <remarks>Коробка лежачей формы попадания вписывает её целиком — для выбора точки прицела этого хватает.</remarks>
        public static bool TryHitBox(CombatAimRay ray, float3 minimum, float3 maximum, float maxDistance, out float distance)
        {
            return TryCrossBox(ray, minimum, maximum, maxDistance, out distance, out _);
        }

        private static bool TryCrossBox(
            CombatAimRay ray,
            float3 minimum,
            float3 maximum,
            float maxDistance,
            out float entry,
            out float exit
        )
        {
            entry = 0f;
            exit = 0f;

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
                float slabEntry = (minimum[axis] - origin) * inverse;
                float slabExit = (maximum[axis] - origin) * inverse;

                if (slabEntry > slabExit)
                    (slabEntry, slabExit) = (slabExit, slabEntry);

                near = math.max(near, slabEntry);
                far = math.min(far, slabExit);

                if (near > far)
                    return false;
            }

            entry = near;
            exit = far;

            return true;
        }
    }
}

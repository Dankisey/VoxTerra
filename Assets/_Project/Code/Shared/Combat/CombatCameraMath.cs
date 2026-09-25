using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Чистые данные виртуальной камеры, общие для aim resolver и клиента.</summary>
    public readonly struct CombatCameraPose
    {
        public readonly float3 Pivot;
        public readonly float3 Position;
        public readonly float3 Forward;

        public CombatCameraPose(float3 pivot, float3 position, float3 forward)
        {
            Pivot = pivot;
            Position = position;
            Forward = forward;
        }
    }

    /// <summary>Луч виртуального прицела после сокращения камеры о воксельный мир.</summary>
    public readonly struct CombatAimRay
    {
        public readonly float3 Origin;
        public readonly float3 Direction;

        public CombatAimRay(float3 origin, float3 direction)
        {
            Origin = origin;
            Direction = direction;
        }
    }

    /// <summary>Общая математика боевой камеры и её безопасного положения.</summary>
    public static class CombatCameraMath
    {
        public const byte MIDDLE_ZOOM = byte.MaxValue / 2;

        private const float MIN_DIRECTION_LENGTH = 0.0001f;
        private const float NORMALIZED_MIDDLE = 0.5f;
        private const float LOWER_ZOOM_STEPS = MIDDLE_ZOOM * 2f;
        private const float UPPER_ZOOM_STEPS = (byte.MaxValue - MIDDLE_ZOOM) * 2f;

        /// <summary>Строит желаемую камеру из серверных параметров и байта zoom.</summary>
        public static CombatCameraPose DesiredPose(float3 feet, float yaw, float pitch, byte zoom, CombatAimParams aim)
        {
            quaternion yawRotation = quaternion.RotateY(yaw);
            quaternion lookRotation = math.mul(yawRotation, quaternion.RotateX(pitch));
            float3 pivot = feet + math.mul(yawRotation, ToFloat3(aim.PivotOffset));
            float3 forward = math.mul(lookRotation, new float3(0f, 0f, 1f));
            float distance = ZoomDistance(zoom, aim.MinZoom, aim.MaxZoom);
            float3 shoulder = math.mul(yawRotation, ToFloat3(aim.ShoulderOffset) * ShoulderScale(distance, aim.MinZoom));
            float3 position = pivot + shoulder - forward * distance;

            return new CombatCameraPose(pivot, position, forward);
        }

        /// <summary>
        /// Во сколько раз смещение к плечу больше заданного на этом расстоянии.
        /// </summary>
        /// <remarks>
        /// Смещение растёт пропорционально расстоянию, потому что кадр задаётся <b>углом</b>,
        /// а не метрами: персонаж, стоящий на четверти ширины экрана при двух метрах,
        /// при шести уезжает почти в центр, если смещение оставить постоянным. Отсчёт идёт
        /// от ближнего зума — на нём кадр и подбирался.
        ///
        /// Ноль и отрицательный <c>MinZoom</c> означали бы каталог, который не прошёл
        /// проверку; на всякий случай масштаб тогда единичный, а не бесконечный.
        /// </remarks>
        public static float ShoulderScale(float distance, float minZoom)
        {
            return minZoom > MIN_DIRECTION_LENGTH ? distance / minZoom : 1f;
        }

        /// <summary>Сокращает путь камеры до первой твёрдой клетки, не пуская её внутрь блока.</summary>
        public static CombatCameraPose ResolveCollision(IWorld world, CombatCameraPose desired, float collisionMargin)
        {
            return ResolveCollision(world, desired, collisionMargin, 0f);
        }

        /// <summary>
        /// Сокращает путь камеры, проверяя не одну линию, а четыре её сдвига в стороны.
        /// </summary>
        /// <remarks>
        /// <b>Одной линии не хватает, и это видно глазами.</b> Камера — не точка: у неё есть
        /// ближняя плоскость, и рельеф рядом с линией «глаз — камера» в эту плоскость попадает,
        /// хотя саму линию не пересекает. Снаружи это выглядит как «поймал ракурс и заглянул
        /// под карту»: задние грани блоков не рисуются, и сквозь склон видно пустоту.
        ///
        /// Проверка идёт четырьмя параллельными лучами, сдвинутыми на радиус щупа поперёк
        /// направления, и берётся самый короткий результат. Это грубее настоящего движения
        /// сферы, но стоит четырёх лучей DDA и решает ровно тот случай, ради которого
        /// заводится.
        ///
        /// Радиус приезжает от сервера вместе с остальными числами прицела: по этому же
        /// положению камеры считается точка прицеливания, и разойдись они — перекрестие
        /// перестанет совпадать с попаданием.
        /// </remarks>
        public static CombatCameraPose ResolveCollision(
            IWorld world,
            CombatCameraPose desired,
            float collisionMargin,
            float probeRadius)
        {
            float3 displacement = desired.Position - desired.Pivot;
            float distance = math.length(displacement);

            if (distance <= MIN_DIRECTION_LENGTH)
                return desired;

            float3 direction = displacement / distance;
            float safeDistance = FreeDistanceOf(world, desired.Pivot, direction, distance, probeRadius);

            if (safeDistance >= distance)
                return desired;

            safeDistance = math.max(0f, safeDistance - math.max(0f, collisionMargin));

            return new CombatCameraPose(desired.Pivot, desired.Pivot + direction * safeDistance, desired.Forward);
        }

        /// <summary>Сколько можно отойти от точки вращения, чтобы ни один щуп не вошёл в блок.</summary>
        private static float FreeDistanceOf(
            IWorld world,
            float3 pivot,
            float3 direction,
            float distance,
            float probeRadius)
        {
            float free = VoxelRaycast.TryFirstSolid(world, pivot, direction, distance, out float hitDistance)
                ? hitDistance
                : distance;

            if (probeRadius <= MIN_DIRECTION_LENGTH)
                return free;

            float3 right = math.normalizesafe(math.cross(math.up(), direction), new float3(1f, 0f, 0f));
            float3 up = math.normalizesafe(math.cross(direction, right), new float3(0f, 1f, 0f));

            free = math.min(free, ProbeDistance(world, pivot + right * probeRadius, direction, distance));
            free = math.min(free, ProbeDistance(world, pivot - right * probeRadius, direction, distance));
            free = math.min(free, ProbeDistance(world, pivot + up * probeRadius, direction, distance));
            free = math.min(free, ProbeDistance(world, pivot - up * probeRadius, direction, distance));

            return free;
        }

        private static float ProbeDistance(IWorld world, float3 origin, float3 direction, float distance)
        {
            return VoxelRaycast.TryFirstSolid(world, origin, direction, distance, out float hitDistance)
                ? hitDistance
                : distance;
        }

        /// <summary>Строит aim ray после того, как позиция камеры уже сокращена столкновением.</summary>
        public static CombatAimRay AimRayOf(CombatCameraPose pose)
        {
            return new CombatAimRay(pose.Position, pose.Forward);
        }

        /// <summary>Преобразует байт zoom в расстояние камеры.</summary>
        public static float ZoomDistance(byte zoom, float minimum, float maximum)
        {
            float normalized = NormalizedZoomOf(zoom);

            return math.lerp(minimum, maximum, normalized);
        }

        /// <summary>Сдвигает zoom на расстояние и снова упаковывает его в сетевой байт.</summary>
        public static byte ZoomByteAfterDistanceDelta(byte zoom, float distanceDelta, CombatAimParams aim)
        {
            float minimum = math.min(aim.MinZoom, aim.MaxZoom);
            float maximum = math.max(aim.MinZoom, aim.MaxZoom);
            float range = maximum - minimum;

            if (range <= MIN_DIRECTION_LENGTH)
                return MIDDLE_ZOOM;

            float distance = math.clamp(ZoomDistance(zoom, minimum, maximum) + distanceDelta, minimum, maximum);
            float normalized = (distance - minimum) / range;

            return ZoomByteOfNormalized(normalized);
        }

        private static float NormalizedZoomOf(byte zoom)
        {
            if (zoom <= MIDDLE_ZOOM)
                return zoom / LOWER_ZOOM_STEPS;

            return NORMALIZED_MIDDLE + (zoom - MIDDLE_ZOOM) / UPPER_ZOOM_STEPS;
        }

        private static byte ZoomByteOfNormalized(float normalized)
        {
            float clamped = math.saturate(normalized);

            if (clamped <= NORMALIZED_MIDDLE)
                return (byte)math.round(clamped * LOWER_ZOOM_STEPS);

            return (byte)(MIDDLE_ZOOM + math.round((clamped - NORMALIZED_MIDDLE) * UPPER_ZOOM_STEPS));
        }

        private static float3 ToFloat3(Vector3 value)
        {
            return new float3(value.x, value.y, value.z);
        }
    }

    /// <summary>DDA-обход воксельной сетки для камеры, прицела и будущих снарядов.</summary>
    public static class VoxelRaycast
    {
        private const float DIRECTION_EPSILON = 0.000001f;
        private const float INFINITY = float.PositiveInfinity;

        /// <summary>Находит расстояние до первой твёрдой клетки в пределах луча.</summary>
        public static bool TryFirstSolid(IWorld world, float3 origin, float3 direction, float maxDistance, out float distance)
        {
            distance = 0f;

            float length = math.length(direction);

            if (length <= DIRECTION_EPSILON || maxDistance < 0f)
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
                    return true;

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
                BoundaryDistance(origin.z, cell.z, step.z, direction.z));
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
            if (distances.x <= distances.y && distances.x <= distances.z)
                return 0;

            return distances.y <= distances.z ? 1 : 2;
        }
    }
}

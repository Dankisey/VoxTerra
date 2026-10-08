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

        private const float MIN_LENGTH = 0.0001f;
        private const float NORMALIZED_MIDDLE = 0.5f;
        private const float LOWER_ZOOM_STEPS = MIDDLE_ZOOM * 2f;
        private const float UPPER_ZOOM_STEPS = (byte.MaxValue - MIDDLE_ZOOM) * 2f;
        private const float NO_PROBE = 0f;
        private const float HALF = 0.5f;
        private const float DUCK_STEP = 0.25f;
        private const float MAX_DUCK = 3f;
        private const int DUCK_REFINE_STEPS = 4;

        /// <summary>Строит желаемую камеру из серверных параметров и байта zoom.</summary>
        public static CombatCameraPose DesiredPose(float3 feet, float yaw, float pitch, byte zoom, CombatAimParams aim)
        {
            float distance = ZoomDistance(zoom, aim.MinZoom, aim.MaxZoom);
            float3 shoulderOffset = ToFloat3(aim.ShoulderOffset) * ShoulderScale(distance, aim.MinZoom);

            return PoseBehind(feet, yaw, pitch, distance, shoulderOffset, aim);
        }

        /// <summary>Камера на заданном расстоянии позади глаз, сдвинутая к плечу в осях курса.</summary>
        /// <remarks>
        /// Прицел лука ставит камеру вплотную к плечу, и смещение там задано метрами: зум на него не влияет.
        /// Точка вращения и направление взгляда те же, что у обычной боевой камеры, поэтому две позы смешиваются
        /// одним сдвигом положения.
        /// </remarks>
        public static CombatCameraPose PoseBehind(
            float3 feet,
            float yaw,
            float pitch,
            float distance,
            float3 shoulderOffset,
            CombatAimParams aim
        )
        {
            float3 pivot = CombatAimOrigin.EyeOf(feet, yaw, aim);
            float3 forward = LookDirection.Of(yaw, pitch);
            float3 shoulder = math.mul(quaternion.RotateY(yaw), shoulderOffset);
            float3 position = pivot + shoulder - forward * distance;

            return new CombatCameraPose(pivot, position, forward);
        }

        /// <summary>Во сколько раз смещение к плечу больше заданного на этом расстоянии.</summary>
        /// <remarks>
        /// Кадр задаётся углом, а не метрами, поэтому смещение растёт с расстоянием; отсчёт от ближнего
        /// зума, на нём кадр подбирался. Непроверенный каталог с нулевым <c>MinZoom</c> даёт единицу.
        /// </remarks>
        public static float ShoulderScale(float distance, float minZoom)
        {
            bool hasMinZoom = minZoom > MIN_LENGTH;

            return hasMinZoom ? distance / minZoom : 1f;
        }

        /// <summary>Сокращает путь камеры до первой твёрдой клетки, не пуская её внутрь блока.</summary>
        public static CombatCameraPose ResolveCollision(IWorld world, CombatCameraPose desired, float collisionMargin)
        {
            return ResolveCollision(world, desired, collisionMargin, NO_PROBE);
        }

        /// <summary>Сокращает путь камеры, проверяя не одну линию, а ещё четыре её сдвига в стороны.</summary>
        /// <remarks>
        /// У камеры есть ближняя плоскость, и склон рядом с линией «глаз — камера» в неё попадает, хотя
        /// линию не пересекает: сквозь него видно пустоту. Четыре параллельных луча грубее движения сферы,
        /// но решают ровно этот случай. Радиус приезжает от сервера: по этой же позе считается прицел.
        /// </remarks>
        public static CombatCameraPose ResolveCollision(
            IWorld world,
            CombatCameraPose desired,
            float collisionMargin,
            float probeRadius
        )
        {
            float3 displacement = desired.Position - desired.Pivot;
            float distance = math.length(displacement);

            if (distance <= MIN_LENGTH)
                return desired;

            float3 direction = displacement / distance;
            float safeDistance = FreeDistanceOf(world, desired.Pivot, direction, distance, probeRadius);

            if (safeDistance >= distance)
                return desired;

            bool isUnderCeiling = IsBlockedByCeiling(world, desired.Pivot, direction, distance);

            if (isUnderCeiling && TryDuckUnder(world, desired, probeRadius, out CombatCameraPose ducked))
                return ducked;

            safeDistance = math.max(0f, safeDistance - math.max(0f, collisionMargin));
            float3 position = desired.Pivot + direction * safeDistance;

            return new CombatCameraPose(desired.Pivot, position, desired.Forward);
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

            if (range <= MIN_LENGTH)
                return MIDDLE_ZOOM;

            float distance = math.clamp(ZoomDistance(zoom, minimum, maximum) + distanceDelta, minimum, maximum);
            float normalized = (distance - minimum) / range;

            return ZoomByteOfNormalized(normalized);
        }

        /// <summary>Упирается ли линия камеры в нижнюю грань блока: над ней карниз или потолок, а не стена.</summary>
        private static bool IsBlockedByCeiling(IWorld world, float3 pivot, float3 direction, float distance)
        {
            bool isBlocked = VoxelRaycast.TryFirstSolid(world, pivot, direction, distance, out _, out float3 faceNormal);

            return isBlocked && faceNormal.y < 0f;
        }

        /// <remarks>
        /// Карниз или потолок над линией камеры не приближает её к игроку: камера опускается под него на той же
        /// дистанции. Опускание — наименьшее, при котором путь от точки вращения свободен; ищется шагами и
        /// уточняется делением пополам, чтобы камера опускалась плавно, а не ступеньками. Не помогает — путь
        /// сокращается, как у стены.
        /// </remarks>
        private static bool TryDuckUnder(IWorld world, CombatCameraPose desired, float probeRadius, out CombatCameraPose ducked)
        {
            ducked = desired;
            float blockedDrop = 0f;
            float clearDrop = -1f;

            for (float drop = DUCK_STEP; drop <= MAX_DUCK; drop += DUCK_STEP)
            {
                if (IsPathFree(world, desired, drop, probeRadius))
                {
                    clearDrop = drop;

                    break;
                }

                blockedDrop = drop;
            }

            if (clearDrop < 0f)
                return false;

            for (int step = 0; step < DUCK_REFINE_STEPS; step++)
            {
                float middle = (blockedDrop + clearDrop) * HALF;

                if (IsPathFree(world, desired, middle, probeRadius))
                    clearDrop = middle;
                else
                    blockedDrop = middle;
            }

            ducked = new CombatCameraPose(desired.Pivot, desired.Position - math.up() * clearDrop, desired.Forward);

            return true;
        }

        private static bool IsPathFree(IWorld world, CombatCameraPose desired, float drop, float probeRadius)
        {
            float3 lowered = desired.Position - math.up() * drop;
            float3 displacement = lowered - desired.Pivot;
            float distance = math.length(displacement);

            return FreeDistanceOf(world, desired.Pivot, displacement / distance, distance, probeRadius) >= distance;
        }

        /// <summary>Сколько можно отойти от точки вращения, чтобы ни один щуп не вошёл в блок.</summary>
        private static float FreeDistanceOf(
            IWorld world,
            float3 pivot,
            float3 direction,
            float distance,
            float probeRadius
        )
        {
            float free = ProbeDistance(world, pivot, direction, distance);

            if (probeRadius <= MIN_LENGTH)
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
}

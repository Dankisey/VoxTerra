using System.Collections.Generic;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Минимальный набор логических форм, из которых собираются удары и хитбоксы.</summary>
    public enum CombatHitShapeType : byte
    {
        Sphere = 0,
        Capsule = 1,
        YawSector = 2
    }

    /// <summary>Одна фигура в мировых координатах; индекс зоны и множитель принадлежат данным, не ригу.</summary>
    public readonly struct CombatHitShape
    {
        public readonly CombatHitShapeType Type;
        public readonly float3 Position;
        public readonly float Yaw;
        public readonly float Radius;
        public readonly float Height;
        public readonly float HalfAngleRadians;
        public readonly byte ZoneIndex;
        public readonly float DamageMultiplier;

        public CombatHitShape(
            CombatHitShapeType type,
            float3 position,
            float yaw,
            float radius,
            float height,
            float halfAngleRadians,
            byte zoneIndex,
            float damageMultiplier
        )
        {
            Type = type;
            Position = position;
            Yaw = yaw;
            Radius = radius;
            Height = height;
            HalfAngleRadians = halfAngleRadians;
            ZoneIndex = zoneIndex;
            DamageMultiplier = damageMultiplier;
        }

        public static CombatHitShape Capsule(float3 feet, float radius, float height, byte zoneIndex, float damageMultiplier)
        {
            const float NO_YAW = 0f;
            const float NO_HALF_ANGLE = 0f;

            return new CombatHitShape(
                CombatHitShapeType.Capsule,
                feet,
                NO_YAW,
                radius,
                height,
                NO_HALF_ANGLE,
                zoneIndex,
                damageMultiplier
            );
        }
    }

    /// <summary>Историческая поза цели: один сетевой идентификатор и набор её логических зон.</summary>
    public readonly struct HitboxPose
    {
        public readonly uint NetworkId;
        public readonly IReadOnlyList<CombatHitShape> Zones;

        public HitboxPose(uint networkId, IReadOnlyList<CombatHitShape> zones)
        {
            NetworkId = networkId;
            Zones = zones;
        }
    }

    /// <summary>Лучший результат пересечения объёма удара с одной позой цели.</summary>
    public readonly struct CombatHitResult
    {
        public readonly uint TargetNetworkId;
        public readonly byte ZoneIndex;
        public readonly float DamageMultiplier;
        public readonly float3 TargetPoint;

        public CombatHitResult(uint targetNetworkId, byte zoneIndex, float damageMultiplier, float3 targetPoint)
        {
            TargetNetworkId = targetNetworkId;
            ZoneIndex = zoneIndex;
            DamageMultiplier = damageMultiplier;
            TargetPoint = targetPoint;
        }
    }

    /// <summary>Чистая проверка попадания, одинаковая для сервера и клиентской косметики.</summary>
    public static class CombatHitQuery
    {
        private const float MIN_RADIUS = 0.0001f;
        private const float VISIBILITY_EPSILON = 0.001f;
        private const float HALF = 0.5f;
        private const uint NO_TARGET = 0u;

        /// <remarks>Из нескольких задетых зон берётся с большим множителем, при равных — с меньшим индексом.</remarks>
        public static bool TryHit(CombatHitShape attack, HitboxPose target, out CombatHitResult result)
        {
            result = default;

            bool hasTarget = target.NetworkId != NO_TARGET && target.Zones != null;

            if (hasTarget == false)
                return false;

            bool hasHit = false;
            CombatHitShape bestZone = default;

            for (int index = 0; index < target.Zones.Count; index++)
            {
                CombatHitShape zone = target.Zones[index];

                if (Intersects(attack, zone) == false)
                    continue;

                bool isWorseThanBest = hasHit && IsBetterZone(zone, bestZone) == false;

                if (isWorseThanBest)
                    continue;

                hasHit = true;
                bestZone = zone;
            }

            if (hasHit == false)
                return false;

            result = new CombatHitResult(target.NetworkId, bestZone.ZoneIndex, bestZone.DamageMultiplier, CenterOf(bestZone));

            return true;
        }

        /// <summary>Проверяет, что между ударом и выбранной зоной нет твёрдого вокселя.</summary>
        public static bool HasVoxelVisibility(IWorld world, CombatHitShape attack, CombatHitResult hit)
        {
            return HasVoxelVisibility(world, attack.Position, hit.TargetPoint);
        }

        /// <summary>Проверяет, что между точкой, откуда смотрят, и точкой цели нет твёрдого вокселя.</summary>
        /// <remarks>
        /// Смотреть можно не из начала фигуры удара: у фигуры способности начало в ступнях,
        /// и луч от них режется ступенькой, поверх которой исполнитель цель видит.
        /// </remarks>
        public static bool HasVoxelVisibility(IWorld world, float3 sightOrigin, float3 targetPoint)
        {
            float3 offset = targetPoint - sightOrigin;
            float distance = math.length(offset);
            bool isTouching = distance <= VISIBILITY_EPSILON;

            if (isTouching)
                return true;

            if (VoxelRaycast.TryFirstSolid(world, sightOrigin, offset, distance, out float wallDistance) == false)
                return true;

            bool isWallBehindTarget = wallDistance >= distance - VISIBILITY_EPSILON;

            return isWallBehindTarget;
        }

        private static bool Intersects(CombatHitShape attack, CombatHitShape target)
        {
            switch (attack.Type)
            {
                case CombatHitShapeType.Sphere:
                    return SphereIntersects(attack, target);

                case CombatHitShapeType.Capsule:
                    return CapsuleIntersects(attack, target);

                case CombatHitShapeType.YawSector:
                    return SectorIntersects(attack, target);

                default:
                    return false;
            }
        }

        private static bool SphereIntersects(CombatHitShape sphere, CombatHitShape target)
        {
            float3 closest = ClosestPointOnVerticalVolume(sphere.Position, target);
            float radius = math.max(MIN_RADIUS, sphere.Radius) + HorizontalRadiusOf(target);

            return math.lengthsq(sphere.Position - closest) <= radius * radius;
        }

        private static bool CapsuleIntersects(CombatHitShape capsule, CombatHitShape target)
        {
            float3 center = CenterOf(target);
            float targetRadius = HorizontalRadiusOf(target);
            float horizontalDistanceSquared = math.lengthsq(new float2(center.x - capsule.Position.x, center.z - capsule.Position.z));
            float radius = math.max(MIN_RADIUS, capsule.Radius) + targetRadius;

            if (horizontalDistanceSquared > radius * radius)
                return false;

            float capsuleBottom = capsule.Position.y;
            float capsuleTop = capsuleBottom + math.max(0f, capsule.Height);
            float targetBottom = BottomOf(target);
            float targetTop = TopOf(target);

            return capsuleBottom <= targetTop && targetBottom <= capsuleTop;
        }

        private static bool SectorIntersects(CombatHitShape sector, CombatHitShape target)
        {
            float3 center = CenterOf(target);
            float2 offset = new float2(center.x - sector.Position.x, center.z - sector.Position.z);
            float targetRadius = HorizontalRadiusOf(target);
            float distance = math.length(offset);
            float radius = math.max(MIN_RADIUS, sector.Radius) + targetRadius;

            if (distance > radius)
                return false;

            float sectorBottom = sector.Position.y;
            float sectorTop = sectorBottom + math.max(0f, sector.Height);
            bool isAboveOrBelow = sectorBottom > TopOf(target) || BottomOf(target) > sectorTop;

            if (isAboveOrBelow)
                return false;

            bool isSectorOriginInsideTarget = distance <= targetRadius;

            if (isSectorOriginInsideTarget)
                return true;

            float angle = math.atan2(offset.x, offset.y);
            float delta = math.abs(WrapRadians(angle - sector.Yaw));
            float angularPadding = math.asin(math.saturate(targetRadius / distance));

            return delta <= math.max(0f, sector.HalfAngleRadians) + angularPadding;
        }

        private static bool IsBetterZone(CombatHitShape candidate, CombatHitShape current)
        {
            if (candidate.DamageMultiplier != current.DamageMultiplier)
                return candidate.DamageMultiplier > current.DamageMultiplier;

            return candidate.ZoneIndex < current.ZoneIndex;
        }

        private static float3 ClosestPointOnVerticalVolume(float3 point, CombatHitShape volume)
        {
            float3 center = CenterOf(volume);
            float bottom = BottomOf(volume);
            float top = TopOf(volume);

            return new float3(center.x, math.clamp(point.y, bottom, top), center.z);
        }

        private static float3 CenterOf(CombatHitShape shape)
        {
            return shape.Type == CombatHitShapeType.Sphere
                ? shape.Position
                : shape.Position + new float3(0f, math.max(0f, shape.Height) * HALF, 0f);
        }

        private static float BottomOf(CombatHitShape shape)
        {
            return shape.Type == CombatHitShapeType.Sphere
                ? shape.Position.y - math.max(MIN_RADIUS, shape.Radius)
                : shape.Position.y;
        }

        private static float TopOf(CombatHitShape shape)
        {
            return shape.Type == CombatHitShapeType.Sphere
                ? shape.Position.y + math.max(MIN_RADIUS, shape.Radius)
                : shape.Position.y + math.max(0f, shape.Height);
        }

        private static float HorizontalRadiusOf(CombatHitShape shape)
        {
            return math.max(MIN_RADIUS, shape.Radius);
        }

        private static float WrapRadians(float radians)
        {
            return math.atan2(math.sin(radians), math.cos(radians));
        }
    }
}

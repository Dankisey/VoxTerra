using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat.Targeting
{
    public enum CombatHitShapeType : byte
    {
        Sphere = 0,
        Capsule = 1,
        YawSector = 2,
        YawBox = 3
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

        /// <summary>Полуразмеры коробки в её осях; у других форм нули.</summary>
        public readonly float3 HalfSize;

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
            HalfSize = float3.zero;
        }

        private CombatHitShape(float3 center, float yaw, float3 halfSize, byte zoneIndex, float damageMultiplier)
        {
            Type = CombatHitShapeType.YawBox;
            Position = center;
            Yaw = yaw;
            Radius = 0f;
            Height = 0f;
            HalfAngleRadians = 0f;
            ZoneIndex = zoneIndex;
            DamageMultiplier = damageMultiplier;
            HalfSize = halfSize;
        }

        /// <remarks>Форма зоны цели и коробка удара: полоса тяжёлого удара перед телом.</remarks>
        public static CombatHitShape YawBox(float3 center, float yaw, float3 halfSize, byte zoneIndex, float damageMultiplier)
        {
            return new CombatHitShape(center, yaw, halfSize, zoneIndex, damageMultiplier);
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

        /// <summary>Та же фигура, шире на запас по горизонтали: дальше вперёд и в стороны.</summary>
        /// <remarks>
        /// Высота прежняя: цель под уступом, до которой удар не опустится, не должна казаться досягаемой.
        /// Шар растёт во все стороны — разделить его по осям нельзя.
        /// </remarks>
        public CombatHitShape GrownSideways(float margin)
        {
            if (Type == CombatHitShapeType.YawBox)
                return YawBox(Position, Yaw, HalfSize + new float3(margin, 0f, margin), ZoneIndex, DamageMultiplier);

            return new CombatHitShape(Type, Position, Yaw, Radius + margin, Height, HalfAngleRadians, ZoneIndex, DamageMultiplier);
        }
    }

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

    /// <summary>Самое раннее касание летящего шара с зоной цели на отрезке его пути.</summary>
    public readonly struct CombatSweepHit
    {
        public readonly uint TargetNetworkId;
        public readonly byte ZoneIndex;
        public readonly float DamageMultiplier;

        /// <summary>Доля отрезка от начала до касания: 0 — шар касался зоны уже в начале.</summary>
        public readonly float Fraction;

        /// <summary>Точка входа на поверхности зоны; если шар начал внутри — его центр.</summary>
        public readonly float3 ContactPoint;

        public CombatSweepHit(uint targetNetworkId, byte zoneIndex, float damageMultiplier, float fraction, float3 contactPoint)
        {
            TargetNetworkId = targetNetworkId;
            ZoneIndex = zoneIndex;
            DamageMultiplier = damageMultiplier;
            Fraction = fraction;
            ContactPoint = contactPoint;
        }
    }

    /// <summary>Чистая проверка попадания, одинаковая для сервера и клиентской косметики.</summary>
    public static class CombatHitQuery
    {
        private const float MIN_RADIUS = 0.0001f;
        private const float VISIBILITY_EPSILON = 0.001f;
        private const float HALF = 0.5f;
        private const uint NO_TARGET = 0u;

        /// <summary>Шагов поиска ближайшего к зоне места на отрезке: сужение в 1.5 раза за шаг, до долей миллиметра на метре.</summary>
        private const int CLOSEST_SEARCH_STEPS = 40;

        private const int ENTRY_SEARCH_STEPS = 30;

        private const float THIRD = 1f / 3f;
        private const float NO_ZONE_GAP = float.MaxValue;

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

        /// <remarks>
        /// Судится весь путь подшага, а не шар в его конце: иначе тонкое тело между концами подшага пролетает насквозь.
        /// Зазор до выпуклой зоны вдоль отрезка выпуклый: сначала ближайшее место, затем пополам — первое касание.
        /// Число шагов поиска фиксировано, поэтому сервер и повтор получают одно и то же.
        /// </remarks>
        public static bool TrySweepSphere(float3 start, float3 end, float radius, HitboxPose target, out CombatSweepHit hit)
        {
            hit = default;

            bool hasTarget = target.NetworkId != NO_TARGET && target.Zones != null;

            if (hasTarget == false)
                return false;

            float sphereRadius = math.max(MIN_RADIUS, radius);
            bool hasHit = false;
            float bestFraction = 0f;
            CombatHitShape bestZone = default;

            for (int index = 0; index < target.Zones.Count; index++)
            {
                CombatHitShape zone = target.Zones[index];

                if (TryEnterZone(start, end, sphereRadius, zone, out float fraction) == false)
                    continue;

                bool isEarlier = hasHit == false || fraction < bestFraction;
                bool isBetterAtTheSameMoment = hasHit && fraction == bestFraction && IsBetterZone(zone, bestZone);

                if (isEarlier == false && isBetterAtTheSameMoment == false)
                    continue;

                hasHit = true;
                bestFraction = fraction;
                bestZone = zone;
            }

            if (hasHit == false)
                return false;

            float3 center = math.lerp(start, end, bestFraction);
            float3 contact = SurfacePointOf(center, bestZone);
            hit = new CombatSweepHit(target.NetworkId, bestZone.ZoneIndex, bestZone.DamageMultiplier, bestFraction, contact);

            return true;
        }

        public static bool HasVoxelVisibility(IWorld world, CombatHitShape attack, CombatHitResult hit)
        {
            return HasVoxelVisibility(world, attack.Position, hit.TargetPoint);
        }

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

                case CombatHitShapeType.YawBox:
                    return BoxIntersects(attack, target);

                default:
                    return false;
            }
        }

        private static bool SphereIntersects(CombatHitShape sphere, CombatHitShape target)
        {
            if (target.Type == CombatHitShapeType.YawBox)
                return SphereTouchesBox(sphere, target);

            float3 closest = ClosestPointOnVerticalVolume(sphere.Position, target);
            float radius = math.max(MIN_RADIUS, sphere.Radius) + HorizontalRadiusOf(target);

            return math.lengthsq(sphere.Position - closest) <= radius * radius;
        }

        private static bool CapsuleIntersects(CombatHitShape capsule, CombatHitShape target)
        {
            if (target.Type == CombatHitShapeType.YawBox)
                return CapsuleTouchesBox(capsule, target);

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
            if (target.Type == CombatHitShapeType.YawBox)
                return SectorTouchesBox(sector, target);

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

        /// <remarks>Обе коробки повёрнуты только вокруг вертикали: перекрытие высоты и разделяющие оси прямоугольников.</remarks>
        private static bool BoxIntersects(CombatHitShape box, CombatHitShape target)
        {
            bool overlapsHeight = BottomOf(target) <= TopOf(box) && BottomOf(box) <= TopOf(target);

            if (overlapsHeight == false)
                return false;

            if (target.Type == CombatHitShapeType.YawBox)
                return RectanglesOverlap(box, target);

            float2 local = ToBoxAxes(CenterOf(target), box).xz;
            float2 closest = math.clamp(local, -box.HalfSize.xz, box.HalfSize.xz);
            float radius = HorizontalRadiusOf(target);

            return math.lengthsq(local - closest) <= radius * radius;
        }

        private static bool RectanglesOverlap(CombatHitShape first, CombatHitShape second)
        {
            float2 offset = second.Position.xz - first.Position.xz;
            float2 firstRight = new float2(math.cos(first.Yaw), -math.sin(first.Yaw));
            float2 firstForward = new float2(math.sin(first.Yaw), math.cos(first.Yaw));
            float2 secondRight = new float2(math.cos(second.Yaw), -math.sin(second.Yaw));
            float2 secondForward = new float2(math.sin(second.Yaw), math.cos(second.Yaw));

            return IsOverlapAlong(firstRight, offset, first, firstRight, firstForward, second, secondRight, secondForward)
                && IsOverlapAlong(firstForward, offset, first, firstRight, firstForward, second, secondRight, secondForward)
                && IsOverlapAlong(secondRight, offset, first, firstRight, firstForward, second, secondRight, secondForward)
                && IsOverlapAlong(secondForward, offset, first, firstRight, firstForward, second, secondRight, secondForward);
        }

        private static bool IsOverlapAlong(
            float2 axis,
            float2 offset,
            CombatHitShape first,
            float2 firstRight,
            float2 firstForward,
            CombatHitShape second,
            float2 secondRight,
            float2 secondForward
        )
        {
            float firstReach = first.HalfSize.x * math.abs(math.dot(firstRight, axis)) + first.HalfSize.z * math.abs(math.dot(firstForward, axis));
            float secondReach = second.HalfSize.x * math.abs(math.dot(secondRight, axis)) + second.HalfSize.z * math.abs(math.dot(secondForward, axis));

            return math.abs(math.dot(offset, axis)) <= firstReach + secondReach;
        }

        private static bool SphereTouchesBox(CombatHitShape sphere, CombatHitShape box)
        {
            float3 local = ToBoxAxes(sphere.Position, box);
            float3 closest = math.clamp(local, -box.HalfSize, box.HalfSize);
            float radius = math.max(MIN_RADIUS, sphere.Radius);

            return math.lengthsq(local - closest) <= radius * radius;
        }

        /// <remarks>Капсула удара вертикальна: круг по горизонтали и перекрытие по высоте.</remarks>
        private static bool CapsuleTouchesBox(CombatHitShape capsule, CombatHitShape box)
        {
            if (OverlapsBoxHeight(capsule, box) == false)
                return false;

            float2 local = ToBoxAxes(capsule.Position, box).xz;
            float2 closest = math.clamp(local, -box.HalfSize.xz, box.HalfSize.xz);
            float radius = math.max(MIN_RADIUS, capsule.Radius);

            return math.lengthsq(local - closest) <= radius * radius;
        }

        /// <remarks>
        /// Горизонтальный сектор против прямоугольника: попадание, если в сектор входит ближайшая точка или угол
        /// прямоугольника либо прямоугольник пересекает луч края или середины сектора.
        /// </remarks>
        private static bool SectorTouchesBox(CombatHitShape sector, CombatHitShape box)
        {
            if (OverlapsBoxHeight(sector, box) == false)
                return false;

            float2 half = box.HalfSize.xz;
            float2 origin = ToBoxAxes(sector.Position, box).xz;
            bool isOriginInside = math.all(math.abs(origin) <= half);

            if (isOriginInside)
                return true;

            float reach = math.max(MIN_RADIUS, sector.Radius);
            float2 closest = math.clamp(origin, -half, half);

            if (math.lengthsq(closest - origin) > reach * reach)
                return false;

            float yaw = sector.Yaw - box.Yaw;
            float halfAngle = math.max(0f, sector.HalfAngleRadians);
            bool hasPointInside = IsInSector(closest, origin, yaw, halfAngle, reach)
                || IsInSector(new float2(-half.x, -half.y), origin, yaw, halfAngle, reach)
                || IsInSector(new float2(-half.x, half.y), origin, yaw, halfAngle, reach)
                || IsInSector(new float2(half.x, -half.y), origin, yaw, halfAngle, reach)
                || IsInSector(new float2(half.x, half.y), origin, yaw, halfAngle, reach);

            if (hasPointInside)
                return true;

            return RayTouchesRectangle(origin, yaw, reach, half)
                || RayTouchesRectangle(origin, yaw - halfAngle, reach, half)
                || RayTouchesRectangle(origin, yaw + halfAngle, reach, half);
        }

        private static bool OverlapsBoxHeight(CombatHitShape attack, CombatHitShape box)
        {
            float attackBottom = attack.Position.y;
            float attackTop = attackBottom + math.max(0f, attack.Height);
            float boxBottom = box.Position.y - box.HalfSize.y;
            float boxTop = box.Position.y + box.HalfSize.y;

            return attackBottom <= boxTop && boxBottom <= attackTop;
        }

        private static bool IsInSector(float2 point, float2 origin, float yaw, float halfAngle, float reach)
        {
            float2 offset = point - origin;
            float distanceSquared = math.lengthsq(offset);

            if (distanceSquared > reach * reach)
                return false;

            if (distanceSquared <= MIN_RADIUS * MIN_RADIUS)
                return true;

            float angle = math.atan2(offset.x, offset.y);

            return math.abs(WrapRadians(angle - yaw)) <= halfAngle;
        }

        private static bool RayTouchesRectangle(float2 origin, float yaw, float reach, float2 half)
        {
            float2 direction = new float2(math.sin(yaw), math.cos(yaw));
            float enter = 0f;
            float exit = reach;

            for (int axis = 0; axis < 2; axis++)
            {
                if (math.abs(direction[axis]) < MIN_RADIUS)
                {
                    bool isOutsideSlab = math.abs(origin[axis]) > half[axis];

                    if (isOutsideSlab)
                        return false;

                    continue;
                }

                float near = (-half[axis] - origin[axis]) / direction[axis];
                float far = (half[axis] - origin[axis]) / direction[axis];
                enter = math.max(enter, math.min(near, far));
                exit = math.min(exit, math.max(near, far));

                if (enter > exit)
                    return false;
            }

            return true;
        }

        private static bool TryEnterZone(float3 start, float3 end, float radius, CombatHitShape zone, out float fraction)
        {
            fraction = 0f;

            if (GapAt(start, end, 0f, radius, zone) <= 0f)
                return true;

            if (IsSegmentFarFrom(start, end, radius, zone))
                return false;

            float low = 0f;
            float high = 1f;

            for (int step = 0; step < CLOSEST_SEARCH_STEPS; step++)
            {
                float third = (high - low) * THIRD;
                float left = low + third;
                float right = high - third;
                bool isLeftCloser = GapAt(start, end, left, radius, zone) <= GapAt(start, end, right, radius, zone);

                if (isLeftCloser)
                    high = right;
                else
                    low = left;
            }

            float closest = (low + high) * HALF;

            if (GapAt(start, end, closest, radius, zone) > 0f)
                return false;

            float outside = 0f;
            float inside = closest;

            for (int step = 0; step < ENTRY_SEARCH_STEPS; step++)
            {
                float middle = (outside + inside) * HALF;

                if (GapAt(start, end, middle, radius, zone) <= 0f)
                    inside = middle;
                else
                    outside = middle;
            }

            fraction = inside;

            return true;
        }

        /// <summary>Зазор между шаром в точке отрезка и зоной; ноль и меньше — касание.</summary>
        private static float GapAt(float3 start, float3 end, float fraction, float radius, CombatHitShape zone)
        {
            float3 center = math.lerp(start, end, fraction);

            return DistanceToZone(center, zone) - radius;
        }

        /// <summary>Расстояние от точки до объёма зоны; внутри — ноль.</summary>
        /// <remarks>Шар и капсула цели — вертикальные объёмы, как в <see cref="SphereIntersects"/>.</remarks>
        private static float DistanceToZone(float3 point, CombatHitShape zone)
        {
            switch (zone.Type)
            {
                case CombatHitShapeType.YawBox:
                    float3 local = ToBoxAxes(point, zone);
                    float3 outside = math.max(math.abs(local) - zone.HalfSize, float3.zero);

                    return math.length(outside);

                case CombatHitShapeType.Sphere:
                case CombatHitShapeType.Capsule:
                    float3 axisPoint = ClosestPointOnVerticalVolume(point, zone);

                    return math.max(0f, math.distance(point, axisPoint) - HorizontalRadiusOf(zone));

                default:
                    return NO_ZONE_GAP;
            }
        }

        /// <summary>Точка поверхности зоны, ближайшая к центру шара; внутри зоны — сам центр.</summary>
        private static float3 SurfacePointOf(float3 center, CombatHitShape zone)
        {
            if (zone.Type == CombatHitShapeType.YawBox)
            {
                float3 local = ToBoxAxes(center, zone);
                float3 closest = math.clamp(local, -zone.HalfSize, zone.HalfSize);

                return zone.Position + math.mul(quaternion.RotateY(zone.Yaw), closest);
            }

            float3 axisPoint = ClosestPointOnVerticalVolume(center, zone);
            float3 offset = center - axisPoint;
            float distance = math.length(offset);
            float zoneRadius = HorizontalRadiusOf(zone);
            bool isInside = distance <= zoneRadius;

            return isInside ? center : axisPoint + offset / distance * zoneRadius;
        }

        /// <summary>Дешёвый отсев: отрезок не подходит к описанному шару зоны ближе радиуса снаряда.</summary>
        private static bool IsSegmentFarFrom(float3 start, float3 end, float radius, CombatHitShape zone)
        {
            BoundingSphereOf(zone, out float3 center, out float boundRadius);
            float3 segment = end - start;
            float lengthSquared = math.lengthsq(segment);
            bool hasLength = lengthSquared > MIN_RADIUS * MIN_RADIUS;
            float share = hasLength ? math.saturate(math.dot(center - start, segment) / lengthSquared) : 0f;
            float reach = boundRadius + radius;

            return math.distancesq(center, start + segment * share) > reach * reach;
        }

        private static void BoundingSphereOf(CombatHitShape zone, out float3 center, out float radius)
        {
            if (zone.Type == CombatHitShapeType.YawBox)
            {
                center = zone.Position;
                radius = math.length(zone.HalfSize);

                return;
            }

            float bottom = BottomOf(zone);
            float top = TopOf(zone);
            float3 axis = CenterOf(zone);
            center = new float3(axis.x, (bottom + top) * HALF, axis.z);
            radius = (top - bottom) * HALF + HorizontalRadiusOf(zone);
        }

        private static float3 ToBoxAxes(float3 point, CombatHitShape box)
        {
            return math.mul(quaternion.RotateY(-box.Yaw), point - box.Position);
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
            bool isCentered = shape.Type == CombatHitShapeType.Sphere || shape.Type == CombatHitShapeType.YawBox;

            return isCentered
                ? shape.Position
                : shape.Position + new float3(0f, math.max(0f, shape.Height) * HALF, 0f);
        }

        private static float BottomOf(CombatHitShape shape)
        {
            if (shape.Type == CombatHitShapeType.YawBox)
                return shape.Position.y - shape.HalfSize.y;

            return shape.Type == CombatHitShapeType.Sphere
                ? shape.Position.y - math.max(MIN_RADIUS, shape.Radius)
                : shape.Position.y;
        }

        private static float TopOf(CombatHitShape shape)
        {
            if (shape.Type == CombatHitShapeType.YawBox)
                return shape.Position.y + shape.HalfSize.y;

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

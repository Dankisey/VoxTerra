using System;
using System.Collections.Generic;
using Unity.Mathematics;

namespace _Project.Code.Shared.Combat
{
    /// <summary>По какой форме в бойца попадают: стоячая капсула от ступней или лежачая вдоль корпуса.</summary>
    /// <remarks>
    /// Форма попадания отдельна от формы движения: капсула движения узкая, чтобы пролезать в проём в блок,
    /// а тело зверя длинное — морда и зад торчали из неё, и стрела в голову пролетала мимо (отзыв КП3 2026-10-05).
    /// Игрок в воде и на планере лежит, и стоячая капсула с ним не совпадала.
    /// Лежачая форма — отрезок вдоль курса с радиусом; проверки попадания раскладывают её на ряд сфер,
    /// и готовая математика сфер работает без новых пересечений. Только числа — едет репликатором.
    /// </remarks>
    public struct BodyHitbox : IEquatable<BodyHitbox>
    {
        /// <summary>Шаг сфер вдоль лежачей формы — доля радиуса: соседние сферы перекрываются, щелей между ними нет.</summary>
        private const float SPHERE_SPACING_SHARE = 0.75f;

        private const int MIN_SPHERES = 2;

        public bool IsLying;

        public float Radius;

        /// <summary>Высота стоячей капсулы от ступней.</summary>
        public float Height;

        /// <summary>Длина лежачей формы между центрами крайних сфер; вся длина — ещё два радиуса.</summary>
        public float Length;

        /// <summary>Высота оси лежачей формы над ступнями.</summary>
        public float CenterHeight;

        /// <summary>Сдвиг середины лежачей формы вперёд по курсу от ступней.</summary>
        public float ForwardOffset;

        /// <summary>Лежит поперёк курса, а не вдоль: крылья летучей мыши.</summary>
        public bool IsAcrossBody;

        public bool Equals(BodyHitbox other)
        {
            return IsLying == other.IsLying
                && Radius == other.Radius
                && Height == other.Height
                && Length == other.Length
                && CenterHeight == other.CenterHeight
                && ForwardOffset == other.ForwardOffset
                && IsAcrossBody == other.IsAcrossBody;
        }

        public static BodyHitbox Standing(float radius, float height)
        {
            return new BodyHitbox
            {
                Radius = radius,
                Height = height
            };
        }

        public static BodyHitbox Lying(float radius, float length, float centerHeight)
        {
            return new BodyHitbox
            {
                IsLying = true,
                Radius = radius,
                Length = length,
                CenterHeight = centerHeight
            };
        }

        public BodyHitbox WithForwardOffset(float forwardOffset)
        {
            ForwardOffset = forwardOffset;

            return this;
        }

        public BodyHitbox WithAcrossBody()
        {
            IsAcrossBody = true;

            return this;
        }

        /// <summary>Кладёт зоны формы в список: стоячую капсулу или ряд сфер вдоль лежачей.</summary>
        public void AddZonesTo(List<CombatHitShape> zones, float3 feet, quaternion rotation, byte zoneIndex, float damageMultiplier)
        {
            if (IsLying == false)
            {
                zones.Add(CombatHitShape.Capsule(feet, Radius, Height, zoneIndex, damageMultiplier));

                return;
            }

            AxisOf(feet, rotation, out float3 start, out float3 end);
            int spheres = math.max(MIN_SPHERES, (int)math.ceil(Length / (Radius * SPHERE_SPACING_SHARE)) + 1);

            for (int index = 0; index < spheres; index++)
            {
                float share = index / (float)(spheres - 1);
                float3 center = math.lerp(start, end, share);
                zones.Add(new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, Radius, 0f, 0f, zoneIndex, damageMultiplier));
            }
        }

        /// <summary>Середина формы в мире: куда целиться и откуда считать попадание.</summary>
        public float3 CenterOf(float3 feet, quaternion rotation)
        {
            if (IsLying == false)
                return feet + new float3(0f, Height * 0.5f, 0f);

            AxisOf(feet, rotation, out float3 start, out float3 end);

            return (start + end) * 0.5f;
        }

        /// <summary>Точка на высоте <paramref name="heightShare"/> формы — у лежачей вдоль оси нет высоты, это её середина.</summary>
        public float3 PointAt(float3 feet, quaternion rotation, float heightShare)
        {
            return IsLying ? CenterOf(feet, rotation) : feet + new float3(0f, Height * heightShare, 0f);
        }

        /// <summary>Коробка по осям мира, в которую форма вписана целиком.</summary>
        public void BoundsOf(float3 feet, quaternion rotation, out float3 minimum, out float3 maximum)
        {
            if (IsLying == false)
            {
                minimum = new float3(feet.x - Radius, feet.y, feet.z - Radius);
                maximum = new float3(feet.x + Radius, feet.y + Height, feet.z + Radius);

                return;
            }

            AxisOf(feet, rotation, out float3 start, out float3 end);
            float3 padding = new float3(Radius);
            minimum = math.min(start, end) - padding;
            maximum = math.max(start, end) + padding;
        }

        /// <summary>Концы оси лежачей формы в мире: по курсу тела, на высоте оси.</summary>
        private void AxisOf(float3 feet, quaternion rotation, out float3 start, out float3 end)
        {
            float3 forward = FlatForwardOf(rotation);
            float3 axis = IsAcrossBody ? new float3(forward.z, 0f, -forward.x) : forward;
            float3 middle = feet + forward * ForwardOffset + new float3(0f, CenterHeight, 0f);
            float3 half = axis * (Length * 0.5f);

            start = middle - half;
            end = middle + half;
        }

        private static float3 FlatForwardOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, new float3(0f, 0f, 1f));

            return math.normalizesafe(new float3(forward.x, 0f, forward.z), new float3(0f, 0f, 1f));
        }
    }
}

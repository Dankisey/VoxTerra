using System;
using System.Collections.Generic;
using _Project.Code.Shared.Combat.Targeting;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.Combat.Hitboxes
{
    /// <summary>Одна коробка попадания в осях тела: X вправо, Y вверх от ступней, Z вперёд по курсу.</summary>
    [Serializable]
    public struct BodyBox : IEquatable<BodyBox>
    {
        [Tooltip("Middle of the box from the feet, in body axes: X right, Y up, Z forward. Meters.")]
        public float3 Center;

        [Tooltip("Full width, height and length of the box. A zero size turns the box off.")]
        public float3 Size;

        public BodyBox(float3 center, float3 size)
        {
            Center = center;
            Size = size;
        }

        public bool IsEmpty => Size.x <= 0f || Size.y <= 0f || Size.z <= 0f;

        public bool Equals(BodyBox other)
        {
            return Center.Equals(other.Center) && Size.Equals(other.Size);
        }
    }

    /// <summary>По каким коробкам в бойца попадают: торс и голова, повёрнутые по курсу тела.</summary>
    /// <remarks>
    /// Слабое место хранится добавкой, а не множителем: пустая форма и запись истории без данных
    /// означают обычную голову, а не голову, которой нельзя нанести урон.
    /// </remarks>
    [Serializable]
    public struct BodyHitbox : IEquatable<BodyHitbox>
    {
        public const byte TORSO_ZONE = 0;
        public const byte HEAD_ZONE = 1;

        private const float HALF = 0.5f;

        public BodyBox Torso;
        public BodyBox Head;

        /// <summary>Сколько урона сверх обычного получает голова: 0.5 — в полтора раза больше, 0 — как торс.</summary>
        public float HeadExtraDamageShare;

        public BodyHitbox(BodyBox torso, BodyBox head)
        {
            Torso = torso;
            Head = head;
            HeadExtraDamageShare = 0f;
        }

        public float HeadDamageMultiplier => 1f + HeadExtraDamageShare;

        /// <summary>Попадание в зону с таким множителем — слабое место: урон больше обычного.</summary>
        public static bool IsWeakSpot(float zoneDamageMultiplier)
        {
            return zoneDamageMultiplier > 1f;
        }

        public bool Equals(BodyHitbox other)
        {
            return Torso.Equals(other.Torso) && Head.Equals(other.Head) && HeadExtraDamageShare.Equals(other.HeadExtraDamageShare);
        }

        public BodyHitbox WithHeadExtraDamageShare(float share)
        {
            BodyHitbox changed = this;
            changed.HeadExtraDamageShare = share;

            return changed;
        }

        /// <summary>Те же урон и слабое место, другие коробки — например, голова опущена в фазе действия.</summary>
        public BodyHitbox WithBoxes(BodyBox torso, BodyBox head)
        {
            BodyHitbox changed = this;
            changed.Torso = torso;
            changed.Head = head;

            return changed;
        }

        /// <summary>Запасная форма без данных вида: одна коробка во всю форму движения, без головы.</summary>
        public static BodyHitbox Standing(float radius, float height)
        {
            float width = radius * 2f;
            BodyBox torso = new BodyBox(new float3(0f, height * HALF, 0f), new float3(width, height, width));

            return new BodyHitbox(torso, default);
        }

        /// <summary>Та же форма, опрокинутая вперёд вокруг точки на высоте <paramref name="pivotHeight"/>: тело лежит головой по курсу.</summary>
        /// <remarks>Пловец и планерист лежат лицом вниз; верх тела уходит вперёд, ширина не меняется.</remarks>
        public BodyHitbox TippedForward(float pivotHeight)
        {
            return WithBoxes(TipForward(Torso, pivotHeight), TipForward(Head, pivotHeight));
        }

        /// <summary>Кладёт зоны торса и головы в список; пустая коробка зоны не даёт. Голова получает свой множитель слабого места.</summary>
        public void AddZonesTo(List<CombatHitShape> zones, float3 feet, quaternion rotation, byte zoneIndex, float damageMultiplier)
        {
            float yaw = YawOf(rotation);
            AddZone(zones, Torso, feet, yaw, zoneIndex, damageMultiplier);
            AddZone(zones, Head, feet, yaw, (byte)(zoneIndex + HEAD_ZONE), damageMultiplier * HeadDamageMultiplier);
        }

        /// <summary>Середина торса в мире: куда целиться и откуда считать попадание.</summary>
        public float3 CenterOf(float3 feet, quaternion rotation)
        {
            return WorldCenterOf(Torso, feet, YawOf(rotation));
        }

        /// <summary>Точка внутри коробки зоны: середина плюс доли полуразмера вправо и вверх в осях тела.</summary>
        /// <remarks>Без головы любая зона даёт торс. Доля 1 — край коробки, 0 — середина.</remarks>
        public float3 PointIn(byte zone, float3 feet, quaternion rotation, float2 share)
        {
            bool isHead = zone == HEAD_ZONE && Head.IsEmpty == false;
            BodyBox box = isHead ? Head : Torso;
            float3 local = box.Center + new float3(share.x * box.Size.x, share.y * box.Size.y, 0f) * HALF;

            return feet + math.mul(quaternion.RotateY(YawOf(rotation)), local);
        }

        /// <summary>Точка по высоте коробок: 0 — низ торса, 1 — верх головы; середина взята по курсу между ними.</summary>
        public float3 PointAt(float3 feet, quaternion rotation, float heightShare)
        {
            float yaw = YawOf(rotation);
            BodyBox top = Head.IsEmpty ? Torso : Head;
            float3 bottomPoint = WorldCenterOf(Torso, feet, yaw) - new float3(0f, Torso.Size.y * HALF, 0f);
            float3 topPoint = WorldCenterOf(top, feet, yaw) + new float3(0f, top.Size.y * HALF, 0f);

            return math.lerp(bottomPoint, topPoint, heightShare);
        }

        /// <summary>Коробка по осям мира, в которую вписаны обе коробки тела.</summary>
        public void BoundsOf(float3 feet, quaternion rotation, out float3 minimum, out float3 maximum)
        {
            float yaw = YawOf(rotation);
            minimum = new float3(float.MaxValue);
            maximum = new float3(float.MinValue);
            Encapsulate(Torso, feet, yaw, ref minimum, ref maximum);

            if (Head.IsEmpty == false)
                Encapsulate(Head, feet, yaw, ref minimum, ref maximum);
        }

        /// <summary>В какую коробку попала точка в осях тела: голова, если точка ближе к ней.</summary>
        public byte ZoneAt(float3 localPoint)
        {
            if (Head.IsEmpty)
                return TORSO_ZONE;

            float torsoDistance = DistanceSquaredToBox(Torso, localPoint);
            float headDistance = DistanceSquaredToBox(Head, localPoint);

            return headDistance < torsoDistance ? HEAD_ZONE : TORSO_ZONE;
        }

        private static void AddZone(List<CombatHitShape> zones, BodyBox box, float3 feet, float yaw, byte zoneIndex, float damageMultiplier)
        {
            if (box.IsEmpty)
                return;

            zones.Add(CombatHitShape.YawBox(WorldCenterOf(box, feet, yaw), yaw, box.Size * HALF, zoneIndex, damageMultiplier));
        }

        private static float3 WorldCenterOf(BodyBox box, float3 feet, float yaw)
        {
            return feet + math.mul(quaternion.RotateY(yaw), box.Center);
        }

        private static void Encapsulate(BodyBox box, float3 feet, float yaw, ref float3 minimum, ref float3 maximum)
        {
            float3 center = WorldCenterOf(box, feet, yaw);
            float3 half = box.Size * HALF;
            float sine = math.abs(math.sin(yaw));
            float cosine = math.abs(math.cos(yaw));
            float3 extent = new float3(half.x * cosine + half.z * sine, half.y, half.x * sine + half.z * cosine);
            minimum = math.min(minimum, center - extent);
            maximum = math.max(maximum, center + extent);
        }

        private static float DistanceSquaredToBox(BodyBox box, float3 localPoint)
        {
            float3 half = box.Size * HALF;
            float3 offset = localPoint - box.Center;
            float3 outside = math.max(math.abs(offset) - half, 0f);

            return math.lengthsq(outside);
        }

        private static BodyBox TipForward(BodyBox box, float pivotHeight)
        {
            if (box.IsEmpty)
                return box;

            float3 center = new float3(box.Center.x, pivotHeight - box.Center.z, box.Center.y - pivotHeight);
            float3 size = new float3(box.Size.x, box.Size.z, box.Size.y);

            return new BodyBox(center, size);
        }

        private static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, new float3(0f, 0f, 1f));

            return math.atan2(forward.x, forward.z);
        }
    }
}

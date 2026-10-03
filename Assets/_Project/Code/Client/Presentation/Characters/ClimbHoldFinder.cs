using _Project.Code.Shared.Combat;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Ищет для кисти или стопы лазающего настоящую грань блока лучом от тела.</summary>
    /// <remarks>
    /// Конечность тянется из тела к своему месту, а оттуда вперёд по курсу корпуса: первая грань на этом
    /// пути и есть опора. Поэтому у вогнутого угла кисть попадает в боковую грань ровно тогда, когда та
    /// перед ней, а точка опоры переходит через ребро без скачка. Кисть без опоры ищет её выше (кромка
    /// карниза над головой), над собой (потолок под карнизом), ниже (верхний край стены) и ближе к телу;
    /// стопа — только перед собой.
    /// </remarks>
    public static class ClimbHoldFinder
    {
        private const float SEARCH_STEP = 0.1f;
        private const float HAND_MAX_RAISE = 0.5f;
        private const float HAND_MAX_DROP = 1f;
        private const float HAND_MAX_SLIDE = 0.5f;
        private const float HAND_MAX_CEILING = 1f;
        private const float MIN_LENGTH = 0.0001f;

        /// <param name="bodyCenter">Точка внутри тела на высоте конечности, откуда она тянется.</param>
        /// <param name="start">Где конечность была бы на плоской стене, но без самой стены: по оси тела.</param>
        /// <param name="reach">Как далеко вперёд от <paramref name="start"/> искать грань, в метрах.</param>
        /// <param name="offWall">Насколько конечность не доходит до грани, в метрах.</param>
        public static bool TryFindFootHold(
            IWorld world,
            Vector3 bodyCenter,
            Vector3 start,
            Vector3 forward,
            float reach,
            float offWall,
            out ClimbHold hold
        )
        {
            return TryCast(world, bodyCenter, start, forward, reach, offWall, out hold);
        }

        /// <param name="towardBody">Горизонтальное направление вдоль стены к середине тела.</param>
        public static bool TryFindHandHold(
            IWorld world,
            Vector3 bodyCenter,
            Vector3 start,
            Vector3 forward,
            Vector3 towardBody,
            float reach,
            float offWall,
            out ClimbHold hold
        )
        {
            if (TryCast(world, bodyCenter, start, forward, reach, offWall, out hold))
                return true;

            for (float raise = SEARCH_STEP; raise <= HAND_MAX_RAISE; raise += SEARCH_STEP)
            {
                if (TryCast(world, bodyCenter, start + Vector3.up * raise, forward, reach, offWall, out hold))
                    return true;
            }

            if (TryCastUp(world, bodyCenter, start, offWall, out hold))
                return true;

            for (float drop = SEARCH_STEP; drop <= HAND_MAX_DROP; drop += SEARCH_STEP)
            {
                if (TryCast(world, bodyCenter, start + Vector3.down * drop, forward, reach, offWall, out ClimbHold lower))
                {
                    hold = OnTopEdge(lower, start.y);

                    return true;
                }
            }

            for (float slide = SEARCH_STEP; slide <= HAND_MAX_SLIDE; slide += SEARCH_STEP)
            {
                if (TryCast(world, bodyCenter, start + towardBody * slide, forward, reach, offWall, out hold))
                    return true;
            }

            return false;
        }

        /// <summary>Кисть, нашедшая стену ниже себя, берётся за её верхний край, но не выше, чем тянулась.</summary>
        private static ClimbHold OnTopEdge(ClimbHold lower, float wantedHeight)
        {
            float edgeTop = Mathf.Floor(lower.Point.y) + 1f;
            Vector3 point = lower.Point;
            point.y = Mathf.Min(edgeTop, wantedHeight);

            return new ClimbHold(point, lower.ToSurface);
        }

        /// <remarks>Сначала путь из тела к месту конечности — сбоку может уже стоять стена, — затем вперёд.</remarks>
        private static bool TryCast(
            IWorld world,
            Vector3 bodyCenter,
            Vector3 start,
            Vector3 forward,
            float reach,
            float offWall,
            out ClimbHold hold
        )
        {
            hold = default(ClimbHold);
            Vector3 toStart = start - bodyCenter;
            float toStartLength = toStart.magnitude;
            bool hasSideways = toStartLength > MIN_LENGTH;

            if (hasSideways && VoxelRaycast.TryFirstSolid(world, bodyCenter, toStart, toStartLength, out float sideDistance, out float3 sideNormal))
                return TryHoldAt(bodyCenter + toStart * (sideDistance / toStartLength), sideNormal, offWall, out hold);

            if (VoxelRaycast.TryFirstSolid(world, start, forward, reach, out float distance, out float3 normal))
                return TryHoldAt(start + forward * distance, normal, offWall, out hold);

            return false;
        }

        /// <summary>Нижняя грань над кистью: под карнизом держатся за его потолок.</summary>
        private static bool TryCastUp(IWorld world, Vector3 bodyCenter, Vector3 start, float offWall, out ClimbHold hold)
        {
            hold = default(ClimbHold);
            Vector3 toStart = start - bodyCenter;
            float toStartLength = toStart.magnitude;
            bool isStartBehindBlock = toStartLength > MIN_LENGTH
                && VoxelRaycast.TryFirstSolid(world, bodyCenter, toStart, toStartLength, out _);

            if (isStartBehindBlock)
                return false;

            if (VoxelRaycast.TryFirstSolid(world, start, Vector3.up, HAND_MAX_CEILING, out float distance, out float3 normal))
                return TryHoldAt(start + Vector3.up * distance, normal, offWall, out hold);

            return false;
        }

        /// <remarks>Нулевая нормаль — луч начался внутри блока: опоры там нет.</remarks>
        private static bool TryHoldAt(Vector3 hit, float3 normal, float offWall, out ClimbHold hold)
        {
            Vector3 outward = normal;
            hold = new ClimbHold(hit + outward * offWall, -outward);

            return math.lengthsq(normal) > 0f;
        }
    }
}

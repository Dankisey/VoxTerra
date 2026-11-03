using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Climb
{
    public sealed class ClimbHoldFinder
    {
        private const float SEARCH_STEP = 0.1f;
        private const float HAND_MAX_RAISE = 0.625f;
        private const float HAND_MAX_DROP = 1.25f;
        private const float HAND_MAX_SLIDE = 0.625f;
        private const float HAND_MAX_CEILING = 1.25f;
        private const float MIN_LENGTH = 0.0001f;
        private readonly VoxelRaycast _voxelRaycast;

        public ClimbHoldFinder(VoxelRaycast voxelRaycastDependency)
        {
            _voxelRaycast = voxelRaycastDependency;
        }

        public bool TryFindFootHold(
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

        public bool TryFindHandHold(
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

        private ClimbHold OnTopEdge(ClimbHold lower, float wantedHeight)
        {
            float edgeTop = Mathf.Floor(lower.Point.y) + 1f;
            Vector3 point = lower.Point;
            point.y = Mathf.Min(edgeTop, wantedHeight);

            return new ClimbHold(point, lower.ToSurface);
        }

        private bool TryCast(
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

            if (hasSideways && _voxelRaycast.TryFirstSolid(world, bodyCenter, toStart, toStartLength, out float sideDistance, out float3 sideNormal))
                return TryHoldAt(bodyCenter + toStart * (sideDistance / toStartLength), sideNormal, offWall, out hold);

            if (_voxelRaycast.TryFirstSolid(world, start, forward, reach, out float distance, out float3 normal))
                return TryHoldAt(start + forward * distance, normal, offWall, out hold);

            return false;
        }

        private bool TryCastUp(IWorld world, Vector3 bodyCenter, Vector3 start, float offWall, out ClimbHold hold)
        {
            hold = default(ClimbHold);
            Vector3 toStart = start - bodyCenter;
            float toStartLength = toStart.magnitude;
            bool isStartBehindBlock = toStartLength > MIN_LENGTH
                && _voxelRaycast.TryFirstSolid(world, bodyCenter, toStart, toStartLength, out _);

            if (isStartBehindBlock)
                return false;

            if (_voxelRaycast.TryFirstSolid(world, start, Vector3.up, HAND_MAX_CEILING, out float distance, out float3 normal))
                return TryHoldAt(start + Vector3.up * distance, normal, offWall, out hold);

            return false;
        }

        private bool TryHoldAt(Vector3 hit, float3 normal, float offWall, out ClimbHold hold)
        {
            Vector3 outward = normal;
            hold = new ClimbHold(hit + outward * offWall, -outward);

            return math.lengthsq(normal) > 0f;
        }
    }
}

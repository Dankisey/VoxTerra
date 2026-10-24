using System.Collections.Generic;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Chunks;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public sealed class MobSpawnVisibility
    {
        private const float MIDDLE_SHARE = 0.5f;
        private const float FULL_CIRCLE_DEGREES = 360f;
        private const float HALF = 0.5f;
        private const float MIN_DISTANCE = 0.0001f;
        private readonly CombatAimOrigin _combatAimOrigin;
        private readonly LookDirection _lookDirection;
        private readonly VoxelRaycast _voxelRaycast;

        public MobSpawnVisibility(
            CombatAimOrigin combatAimOriginDependency,
            LookDirection lookDirectionDependency,
            VoxelRaycast voxelRaycastDependency
        )
        {
            _combatAimOrigin = combatAimOriginDependency;
            _lookDirection = lookDirectionDependency;
            _voxelRaycast = voxelRaycastDependency;
        }

        public bool IsAllowed(
            float3 feet,
            MovementBody body,
            IReadOnlyList<GameEntity> players,
            IWorld world,
            CombatAimParams aim,
            float minDistance,
            float viewAngleDegrees
        )
        {
            foreach (GameEntity player in players)
            {
                float2 flatDifference = feet.xz - player.position.Value.xz;
                bool isTooClose = math.lengthsq(flatDifference) < minDistance * minDistance;

                if (isTooClose || player.hasInput == false)
                    return false;

                float3 eye = _combatAimOrigin.Of(player.position.Value, aim, player.input.Value);
                float3 forward = _lookDirection.Of(player.input.Value.Yaw, player.input.Value.Pitch);
                bool hasKnownView = math.all(math.isfinite(eye)) && math.all(math.isfinite(forward));

                if (hasKnownView == false)
                    return false;

                if (CanBeSeen(world, eye, forward, feet, body, viewAngleDegrees))
                    return false;
            }

            return players.Count > 0;
        }

        private bool CanBeSeen(
            IWorld world,
            float3 eye,
            float3 forward,
            float3 feet,
            MovementBody body,
            float viewAngleDegrees
        )
        {
            float3 top = feet + new float3(0f, body.Height, 0f);
            float3 middle = feet + new float3(0f, body.Height * MIDDLE_SHARE, 0f);

            return IsBodyRowSeen(world, eye, forward, top, body.Radius, viewAngleDegrees)
                || IsBodyRowSeen(world, eye, forward, middle, body.Radius, viewAngleDegrees)
                || IsBodyRowSeen(world, eye, forward, feet, body.Radius, viewAngleDegrees);
        }

        private bool IsBodyRowSeen(IWorld world, float3 eye, float3 forward, float3 center, float radius, float viewAngleDegrees)
        {
            const int FIRST_SIDE = -1;
            const int LAST_SIDE = 1;

            for (int x = FIRST_SIDE; x <= LAST_SIDE; x++)
            {
                for (int z = FIRST_SIDE; z <= LAST_SIDE; z++)
                {
                    float3 point = center + new float3(x * radius, 0f, z * radius);

                    if (IsPointSeen(world, eye, forward, point, radius, viewAngleDegrees))
                        return true;
                }
            }

            return false;
        }

        private bool IsPointSeen(
            IWorld world,
            float3 eye,
            float3 forward,
            float3 point,
            float radius,
            float viewAngleDegrees
        )
        {
            float3 offset = point - eye;
            float length = math.length(offset);

            if (length <= MIN_DISTANCE)
                return true;

            float halfAngle = math.radians(viewAngleDegrees * HALF);
            float bodyMargin = math.asin(math.min(radius / length, 1f));
            float cosineLimit = math.cos(math.min(halfAngle + bodyMargin, math.PI));
            bool isInView = viewAngleDegrees >= FULL_CIRCLE_DEGREES || math.dot(forward, offset / length) >= cosineLimit;

            if (isInView == false)
                return false;

            // Unknown chunks cannot prove that the spawn is hidden.
            if (HasRayResidents(world, eye, point) == false)
                return true;

            bool isBlocked = _voxelRaycast.TryFirstSolid(world, eye, offset, length, out _);

            return isBlocked == false;
        }

        private bool HasRayResidents(IWorld world, float3 eye, float3 point)
        {
            int3 first = default(ChunkCoordinates).ToChunk((int3)math.floor(math.min(eye, point)));
            int3 last = default(ChunkCoordinates).ToChunk((int3)math.floor(math.max(eye, point)));

            for (int y = first.y; y <= last.y; y++)
            {
                for (int z = first.z; z <= last.z; z++)
                {
                    for (int x = first.x; x <= last.x; x++)
                    {
                        if (world.IsResident(new int3(x, y, z)) == false)
                            return false;
                    }
                }
            }

            return true;
        }
    }
}

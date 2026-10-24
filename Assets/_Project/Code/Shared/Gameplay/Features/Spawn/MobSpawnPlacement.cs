using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Shared.World.Generation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    public sealed class MobSpawnPlacement
    {
        private const int FEET_ABOVE_SURFACE = 1;
        private readonly GroundSpawnPlacement _groundSpawnPlacement;
        private readonly MobSpawnArea _mobSpawnArea;

        public MobSpawnPlacement(GroundSpawnPlacement groundSpawnPlacementDependency, MobSpawnArea mobSpawnAreaDependency)
        {
            _groundSpawnPlacement = groundSpawnPlacementDependency;
            _mobSpawnArea = mobSpawnAreaDependency;
        }

        public bool TryAt(
            IWorld world,
            WorldSeed seed,
            float2 column,
            MobSpeciesDefinition species,
            out float3 groundFeet
        )
        {
            int surface = default(TerrainShape).SurfaceHeight(column, seed.Value, seed.Terrain);
            float3 wantedFeet = new float3(column.x, surface + FEET_ABOVE_SURFACE, column.y);
            MovementBody body = new MovementBody { Radius = species.Radius, Height = species.Height };
            bool isLand = wantedFeet.y > seed.Terrain.SeaLevel + FEET_ABOVE_SURFACE;
            groundFeet = wantedFeet;

            if (isLand == false || _groundSpawnPlacement.TryAt(world, wantedFeet, body, out groundFeet) == false)
                return false;

            if (species.IsFlying == false)
                return true;

            float3 flyingFeet = groundFeet + new float3(0f, species.HoverHeight, 0f);
            bool hasResidents = _mobSpawnArea.HasBodyResidents(world, groundFeet, body.Radius, body.Height + species.HoverHeight);
            bool isBlocked = default(VoxelBox).IsBlockedBetween(world, groundFeet, flyingFeet, body.Radius, body.Height);

            return hasResidents && isBlocked == false;
        }

        public bool CanFitWithoutOverlap(float3 feet, MovementBody body, IReadOnlyList<GameEntity> bodies)
        {
            foreach (GameEntity other in bodies)
            {
                MovementBody otherBody = new MovementBody { Radius = other.capsuleShape.Radius, Height = other.capsuleShape.Height };

                if (AreOverlapping(feet, body, other.position.Value, otherBody))
                    return false;
            }

            return true;
        }

        public bool AreOverlapping(float3 feet, MovementBody body, float3 otherFeet, MovementBody otherBody)
        {
            bool isAboveOrBelow = feet.y >= otherFeet.y + otherBody.Height || feet.y + body.Height <= otherFeet.y;
            float2 difference = feet.xz - otherFeet.xz;
            float sumRadii = body.Radius + otherBody.Radius;

            return isAboveOrBelow == false && math.lengthsq(difference) < sumRadii * sumRadii;
        }
    }
}

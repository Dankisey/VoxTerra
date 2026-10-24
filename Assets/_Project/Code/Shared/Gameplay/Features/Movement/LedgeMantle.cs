using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class LedgeMantle
    {
        private const float OVER_THE_EDGE = 0.05f;
        private readonly LedgeFinder _ledgeFinder;
        private readonly WallFinder _wallFinder;

        public LedgeMantle(LedgeFinder ledgeFinderDependency, WallFinder wallFinderDependency)
        {
            _ledgeFinder = ledgeFinderDependency;
            _wallFinder = wallFinderDependency;
        }

        public bool TryStart(
            IWorld world,
            float3 feet,
            ClimbWallSide side,
            float halfWidth,
            float height,
            float maxHeight,
            ref ClimbState climb
        )
        {
            float3 toWall = _wallFinder.DirectionOf(side);
            bool hasLedge = _ledgeFinder.TryFindAhead(
                world,
                feet,
                toWall,
                WallFinder.PROBE_DISTANCE,
                halfWidth,
                height,
                maxHeight,
                out float ledgeTop
            );

            if (hasLedge == false)
                return false;

            float wallFace = _wallFinder.FaceCoordinate(feet, side, halfWidth);
            float3 target = _wallFinder.WithCoordinateAlong(feet, side, wallFace + _wallFinder.SignOf(side) * (halfWidth + OVER_THE_EDGE));
            target.y = ledgeTop;

            bool isFreeOnLedge = default(VoxelBox).IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canStand = isFreeOnLedge && default(VoxelBox).IsSupported(world, target, halfWidth);

            if (canStand == false)
                return false;

            climb.Mode = ClimbMode.Mantling;
            climb.Wall = side;
            climb.FromWall = side;
            climb.TransitionProgress = 0f;
            climb.TransitionFrom = feet;
            climb.TransitionVia = feet;
            climb.TransitionTo = target;

            return true;
        }
    }
}

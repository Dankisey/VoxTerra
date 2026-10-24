using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class ClimbCorners
    {
        private const float SIDE_GAP = 0.01f;

        private const float PAST_THE_FRONT = 0.05f;

        private const float CENTER_HALF_WIDTH = 0.05f;

        private const float LIP_GAP = 0.01f;

        private const float ONE_BLOCK = 1f;
        private const float HALF = 0.5f;
        private readonly WallFinder _wallFinder;

        public ClimbCorners(WallFinder wallFinderDependency)
        {
            _wallFinder = wallFinderDependency;
        }

        public bool IsCenterOnWall(IWorld world, float3 feet, ClimbWallSide wall, float height)
        {
            return _wallFinder.IsHolding(world, feet, wall, CENTER_HALF_WIDTH, height);
        }

        public bool TryTurnInto(IWorld world, float3 feet, float3 along, float halfWidth, float height, ref ClimbState climb)
        {
            ClimbWallSide side = _wallFinder.SideOf(along);

            if (_wallFinder.IsHolding(world, feet, side, halfWidth, height) == false)
                return false;

            climb.Wall = side;
            climb.FromWall = side;

            return true;
        }

        public float InnerCornerTurn(IWorld world, float3 feet, ClimbWallSide wall, float halfWidth, float height, float reach)
        {
            float3 alongWall = math.cross(math.up(), _wallFinder.DirectionOf(wall));
            float turnRight = TurnTowardSide(world, feet, wall, alongWall, halfWidth, height, reach);
            float turnLeft = TurnTowardSide(world, feet, wall, -alongWall, halfWidth, height, reach);

            return turnRight + turnLeft;
        }

        public bool TryMeasureSideWall(
            IWorld world,
            float3 feet,
            ClimbWallSide side,
            float halfWidth,
            float height,
            float reach,
            out float gap
        )
        {
            float bodySide = _wallFinder.CoordinateAlong(feet, side) + _wallFinder.SignOf(side) * halfWidth;
            float sideFace = _wallFinder.FaceCoordinate(feet, side, halfWidth);
            gap = math.max(0f, math.abs(sideFace - bodySide));

            if (gap > reach)
                return false;

            float3 atTheSideFace = feet + _wallFinder.DirectionOf(side) * gap;

            return _wallFinder.IsHolding(world, atTheSideFace, side, halfWidth, height);
        }

        public bool TryWrapAround(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float3 along,
            float halfWidth,
            float height,
            ref ClimbState climb
        )
        {
            ClimbWallSide stepSide = _wallFinder.SideOf(along);
            float stepSign = _wallFinder.SignOf(stepSide);
            float center = _wallFinder.CoordinateAlong(feet, stepSide);
            float wallEnd = stepSign > 0f ? math.floor(center) : math.ceil(center);
            float wallFace = _wallFinder.FaceCoordinate(feet, wall, halfWidth);
            float wallSign = _wallFinder.SignOf(wall);

            float3 pastTheEdge = _wallFinder.WithCoordinateAlong(feet, stepSide, wallEnd + stepSign * (halfWidth + SIDE_GAP));
            float3 target = _wallFinder.WithCoordinateAlong(pastTheEdge, wall, wallFace + wallSign * (halfWidth + PAST_THE_FRONT));
            ClimbWallSide sideFace = _wallFinder.SideOf(-along);

            bool isEdgeFree = default(VoxelBox).IsBlocked(world, pastTheEdge, halfWidth, height, out _, out _) == false;
            bool isTargetFree = default(VoxelBox).IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isEdgeFree && isTargetFree && _wallFinder.IsHolding(world, target, sideFace, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.WrappingCorner, wall, sideFace, feet, pastTheEdge, target);

            return true;
        }

        public bool TryClimbPastOverhang(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float halfWidth,
            float height,
            ClimbSettings settings,
            ref ClimbState climb
        )
        {
            float3 awayFromWall = -_wallFinder.DirectionOf(wall);
            float3 outside = feet + awayFromWall * ONE_BLOCK;
            float3 target = outside + math.up() * settings.OverhangLift;
            bool isOutsideFree = default(VoxelBox).IsBlocked(world, outside, halfWidth, height, out _, out _) == false;
            bool isTargetFree = default(VoxelBox).IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isOutsideFree && isTargetFree && _wallFinder.IsHolding(world, target, wall, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.PassingOverhang, wall, wall, feet, feet, target);

            return true;
        }

        public bool TryClimbUnderOverhang(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float halfWidth,
            float height,
            ClimbSettings settings,
            ref ClimbState climb
        )
        {
            float lowerHalf = height * HALF;
            bool isLowerHalfOnWall = _wallFinder.IsTouching(world, feet, wall, halfWidth, lowerHalf);
            bool isUpperHalfOnWall = _wallFinder.IsTouching(world, feet + math.up() * lowerHalf, wall, halfWidth, lowerHalf);

            if (isLowerHalfOnWall || isUpperHalfOnWall == false)
                return false;

            float lipBottom = LipBottomAbove(world, feet, wall, halfWidth, height);
            float3 toWall = _wallFinder.DirectionOf(wall);
            float3 target = feet + toWall * ONE_BLOCK;
            target.y = math.min(feet.y, lipBottom - height - LIP_GAP);
            float3 belowLip = new float3(feet.x, target.y, feet.z);

            bool isDropFree = default(VoxelBox).IsBlocked(world, belowLip, halfWidth, height, out _, out _) == false;
            bool isTargetFree = default(VoxelBox).IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isDropFree && isTargetFree && _wallFinder.IsHolding(world, target, wall, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.PassingOverhang, wall, wall, feet, feet, target);

            return true;
        }

        public bool TryStartSlip(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float halfWidth,
            float height,
            ClimbSettings settings,
            ref ClimbState climb
        )
        {
            float3 awayFromWall = -_wallFinder.DirectionOf(wall);
            float3 swung = feet + awayFromWall * settings.SlipDistance;
            bool isSwingFree = default(VoxelBox).IsBlocked(world, swung, halfWidth, height, out _, out _) == false;

            if (isSwingFree == false)
                return false;

            StartTransition(ref climb, ClimbMode.Slipping, wall, wall, feet, feet, swung);

            return true;
        }

        private float LipBottomAbove(IWorld world, float3 feet, ClimbWallSide wall, float halfWidth, float height)
        {
            int firstLayer = (int)math.floor(feet.y);
            int lastLayer = (int)math.floor(feet.y + height);

            for (int layer = firstLayer; layer <= lastLayer; layer++)
            {
                float3 slice = new float3(feet.x, layer, feet.z);

                if (_wallFinder.IsTouching(world, slice, wall, halfWidth, ONE_BLOCK))
                    return layer;
            }

            return feet.y + height;
        }

        private float TurnTowardSide(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float3 direction,
            float halfWidth,
            float height,
            float reach
        )
        {
            ClimbWallSide side = _wallFinder.SideOf(direction);

            if (TryMeasureSideWall(world, feet, side, halfWidth, height, reach, out float gap) == false)
                return 0f;

            float closeness = 1f - gap / reach;

            return _wallFinder.TurnBetween(wall, side) * HALF * closeness;
        }

        private void StartTransition(
            ref ClimbState climb,
            ClimbMode mode,
            ClimbWallSide fromWall,
            ClimbWallSide toWall,
            float3 from,
            float3 via,
            float3 to
        )
        {
            climb.Mode = mode;
            climb.FromWall = fromWall;
            climb.Wall = toWall;
            climb.TransitionProgress = 0f;
            climb.TransitionFrom = from;
            climb.TransitionVia = via;
            climb.TransitionTo = to;
        }
    }
}

using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Переходы лазающего там, где плоская стена кончается: углы и карниз.</summary>
    /// <remarks>
    /// Стены вокселей сходятся только под прямым углом. Вогнутый угол — поворот на месте к стене,
    /// в которую упёрся шаг вбок; выгнутый — переход за край на боковую грань того же блока. Уступ
    /// стены при движении вбок проходится этими двумя поворотами подряд. Карниз в блок над головой
    /// обходится шагом от стены и подъёмом на его переднюю грань; под карнизом глубже тело срывается.
    /// Каждая точка проверяется коробкой движения, поэтому переход не ставит тело в блоки.
    /// </remarks>
    public static class ClimbCorners
    {
        /// <summary>Зазор между телом и боковой гранью после поворота за внешний угол, в метрах.</summary>
        private const float SIDE_GAP = 0.01f;

        /// <summary>Насколько тело после внешнего угла заходит за линию прежней стены, в метрах.</summary>
        private const float PAST_THE_FRONT = 0.05f;

        /// <summary>Допуск, с которым край стены считается пройденным.</summary>
        private const float EDGE_TOLERANCE = 0.01f;

        private const float ONE_BLOCK = 1f;

        /// <summary>Внутренний угол: шаг вбок упёрся в перпендикулярную стену — поворот к ней на месте.</summary>
        /// <param name="along">Куда шагали вдоль стены, единичный вектор по оси.</param>
        public static bool TryTurnInto(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float3 along,
            float halfWidth,
            float height,
            uint tick,
            ref ClimbState climb
        )
        {
            ClimbWallSide side = WallFinder.SideOf(along);

            if (WallFinder.IsTouching(world, feet, side, halfWidth, height) == false)
                return false;

            StartShift(ref climb, wall, side, feet, feet, tick);

            return true;
        }

        /// <summary>Внешний угол: шаг вбок увёл тело за край стены — переход на боковую грань того же блока.</summary>
        /// <param name="feet">Ступни после шага, уже не касающиеся стены.</param>
        /// <param name="along">Куда шагали вдоль стены, единичный вектор по оси.</param>
        public static bool TryWrapAround(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float3 along,
            float halfWidth,
            float height,
            uint tick,
            ref ClimbState climb
        )
        {
            ClimbWallSide stepSide = WallFinder.SideOf(along);
            float stepSign = WallFinder.SignOf(stepSide);
            float trailingEdge = WallFinder.CoordinateAlong(feet, stepSide) - stepSign * halfWidth;
            float wallEnd = stepSign > 0f
                ? math.floor(trailingEdge + EDGE_TOLERANCE)
                : math.ceil(trailingEdge - EDGE_TOLERANCE);
            float wallFace = WallFinder.FaceCoordinate(feet, wall, halfWidth);
            float wallSign = WallFinder.SignOf(wall);

            float3 target = WallFinder.WithCoordinateAlong(feet, stepSide, wallEnd + stepSign * (halfWidth + SIDE_GAP));
            target = WallFinder.WithCoordinateAlong(target, wall, wallFace + wallSign * (halfWidth + PAST_THE_FRONT));
            ClimbWallSide sideFace = WallFinder.SideOf(-along);

            bool isFree = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isFree && WallFinder.IsTouching(world, target, sideFace, halfWidth, height);

            if (canHold == false)
                return false;

            StartShift(ref climb, wall, sideFace, feet, target, tick);

            return true;
        }

        /// <summary>Карниз в один блок над головой: шаг от стены и подъём на его переднюю грань.</summary>
        public static bool TryClimbPastOverhang(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float halfWidth,
            float height,
            ClimbSettings settings,
            uint tick,
            ref ClimbState climb
        )
        {
            float3 awayFromWall = -WallFinder.DirectionOf(wall);
            float3 outside = feet + awayFromWall * ONE_BLOCK;
            float3 target = outside + math.up() * settings.OverhangLift;
            bool isOutsideFree = VoxelBox.IsBlocked(world, outside, halfWidth, height, out _, out _) == false;
            bool isTargetFree = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isOutsideFree && isTargetFree && WallFinder.IsTouching(world, target, wall, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.PassingOverhang, wall, wall, feet, target, tick);

            return true;
        }

        /// <summary>Карниз глубже блока: тело отходит под ним от стены, уходит в горизонталь и срывается.</summary>
        /// <remarks>
        /// Вызывается, когда подъём упёрся в потолок, а перелезть за один блок нельзя. Срыв — переход
        /// с известным концом: отпускает стену уже шаг лазания, когда переход закончился.
        /// </remarks>
        public static bool TryStartSlip(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float halfWidth,
            float height,
            ClimbSettings settings,
            uint tick,
            ref ClimbState climb
        )
        {
            float3 awayFromWall = -WallFinder.DirectionOf(wall);
            float3 swung = feet + awayFromWall * settings.SlipDistance;
            bool isSwingFree = VoxelBox.IsBlocked(world, swung, halfWidth, height, out _, out _) == false;

            if (isSwingFree == false)
                return false;

            StartTransition(ref climb, ClimbMode.Slipping, wall, wall, feet, swung, tick);

            return true;
        }

        private static void StartShift(ref ClimbState climb, ClimbWallSide fromWall, ClimbWallSide toWall, float3 from, float3 to, uint tick)
        {
            StartTransition(ref climb, ClimbMode.Shifting, fromWall, toWall, from, to, tick);
        }

        private static void StartTransition(
            ref ClimbState climb,
            ClimbMode mode,
            ClimbWallSide fromWall,
            ClimbWallSide toWall,
            float3 from,
            float3 to,
            uint tick
        )
        {
            climb.Mode = mode;
            climb.FromWall = fromWall;
            climb.Wall = toWall;
            climb.TransitionStartedAtTick = tick;
            climb.TransitionFrom = from;
            climb.TransitionTo = to;
        }
    }
}

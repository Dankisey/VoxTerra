using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Переходы лазающего там, где плоская стена кончается: углы и карниз.</summary>
    /// <remarks>
    /// Стены вокселей сходятся только под прямым углом. У вогнутого угла корпус доворачивается
    /// к боковой стене по мере приближения, а упёршись, лазающий просто продолжает по ней. Выгнутый
    /// угол — переход за ребро на боковую грань того же блока, как только за край ушла середина
    /// тела, а не всё тело: иначе руки держались бы за воздух. Уступ стены при движении вбок
    /// проходится этими двумя поворотами подряд. Карниз в блок проходится в обе стороны: наверх —
    /// шагом от стены на его переднюю грань, вниз — под кромку к стене. Под карнизом глубже тело
    /// срывается. Каждая точка пути проверяется коробкой движения.
    /// </remarks>
    public static class ClimbCorners
    {
        /// <summary>Зазор между телом и боковой гранью после поворота за выгнутый угол, в метрах.</summary>
        private const float SIDE_GAP = 0.01f;

        /// <summary>Насколько тело после выгнутого угла заходит за линию прежней стены, в метрах.</summary>
        private const float PAST_THE_FRONT = 0.05f;

        /// <summary>Полуширина щупа середины тела: держится ли за стену сама середина.</summary>
        private const float CENTER_HALF_WIDTH = 0.05f;

        /// <summary>Зазор между макушкой и нижней гранью кромки после спуска под карниз, в метрах.</summary>
        private const float LIP_GAP = 0.01f;

        private const float ONE_BLOCK = 1f;
        private const float HALF = 0.5f;

        /// <summary>Держится ли за стену сама середина тела — стена перед ней у рук.</summary>
        public static bool IsCenterOnWall(IWorld world, float3 feet, ClimbWallSide wall, float height)
        {
            return WallFinder.IsHolding(world, feet, wall, CENTER_HALF_WIDTH, height);
        }

        /// <summary>Вогнутый угол: шаг вбок упёрся в перпендикулярную стену — дальше лазание по ней.</summary>
        /// <remarks>
        /// Перехода нет: корпус уже довёрнут на диагональ угла (<see cref="InnerCornerTurn"/>), и с
        /// новой стены он смотрит туда же. Смена стены меняет только то, вдоль чего идёт шаг.
        /// </remarks>
        /// <param name="along">Куда шагали вдоль стены, единичный вектор по оси.</param>
        public static bool TryTurnInto(IWorld world, float3 feet, float3 along, float halfWidth, float height, ref ClimbState climb)
        {
            ClimbWallSide side = WallFinder.SideOf(along);

            if (WallFinder.IsHolding(world, feet, side, halfWidth, height) == false)
                return false;

            climb.Wall = side;
            climb.FromWall = side;

            return true;
        }

        /// <summary>Насколько корпус довёрнут к боковой стене вогнутого угла, в радианах.</summary>
        /// <remarks>
        /// Чем ближе боковая стена, тем сильнее поворот: вплотную корпус смотрит в диагональ угла,
        /// дальше <paramref name="reach"/> — прямо в стену. Со стороны угла руки и ноги начинают
        /// браться за боковую стену заранее, до того как игрок решит в него повернуть.
        /// </remarks>
        public static float InnerCornerTurn(IWorld world, float3 feet, ClimbWallSide wall, float halfWidth, float height, float reach)
        {
            float3 alongWall = math.cross(math.up(), WallFinder.DirectionOf(wall));
            float turnRight = TurnTowardSide(world, feet, wall, alongWall, halfWidth, height, reach);
            float turnLeft = TurnTowardSide(world, feet, wall, -alongWall, halfWidth, height, reach);

            return turnRight + turnLeft;
        }

        /// <summary>Есть ли сбоку стена, за которую держатся руки, и сколько до неё от бока тела.</summary>
        /// <param name="side">Сторона, в которой искать стену, — вдоль основной стены.</param>
        /// <param name="gap">От бока тела до боковой стены, в метрах.</param>
        public static bool TryMeasureSideWall(
            IWorld world,
            float3 feet,
            ClimbWallSide side,
            float halfWidth,
            float height,
            float reach,
            out float gap
        )
        {
            float bodySide = WallFinder.CoordinateAlong(feet, side) + WallFinder.SignOf(side) * halfWidth;
            float sideFace = WallFinder.FaceCoordinate(feet, side, halfWidth);
            gap = math.max(0f, math.abs(sideFace - bodySide));

            if (gap > reach)
                return false;

            float3 atTheSideFace = feet + WallFinder.DirectionOf(side) * gap;

            return WallFinder.IsHolding(world, atTheSideFace, side, halfWidth, height);
        }

        /// <summary>Выгнутый угол: середина тела ушла за край стены — переход вокруг ребра на боковую грань.</summary>
        /// <remarks>
        /// Путь — ломаная: вдоль прежней грани, пока тело целиком не выйдет за ребро, потом к боковой
        /// грани. Корпус за это время поворачивается на прямой угол и проходит диагональ.
        /// </remarks>
        /// <param name="feet">Ступни после шага: середина тела уже за краем.</param>
        /// <param name="along">Куда шагали вдоль стены, единичный вектор по оси.</param>
        public static bool TryWrapAround(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float3 along,
            float halfWidth,
            float height,
            ref ClimbState climb
        )
        {
            ClimbWallSide stepSide = WallFinder.SideOf(along);
            float stepSign = WallFinder.SignOf(stepSide);
            float center = WallFinder.CoordinateAlong(feet, stepSide);
            float wallEnd = stepSign > 0f ? math.floor(center) : math.ceil(center);
            float wallFace = WallFinder.FaceCoordinate(feet, wall, halfWidth);
            float wallSign = WallFinder.SignOf(wall);

            float3 pastTheEdge = WallFinder.WithCoordinateAlong(feet, stepSide, wallEnd + stepSign * (halfWidth + SIDE_GAP));
            float3 target = WallFinder.WithCoordinateAlong(pastTheEdge, wall, wallFace + wallSign * (halfWidth + PAST_THE_FRONT));
            ClimbWallSide sideFace = WallFinder.SideOf(-along);

            bool isEdgeFree = VoxelBox.IsBlocked(world, pastTheEdge, halfWidth, height, out _, out _) == false;
            bool isTargetFree = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isEdgeFree && isTargetFree && WallFinder.IsHolding(world, target, sideFace, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.Shifting, wall, sideFace, feet, pastTheEdge, target);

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
            ref ClimbState climb
        )
        {
            float3 awayFromWall = -WallFinder.DirectionOf(wall);
            float3 outside = feet + awayFromWall * ONE_BLOCK;
            float3 target = outside + math.up() * settings.OverhangLift;
            bool isOutsideFree = VoxelBox.IsBlocked(world, outside, halfWidth, height, out _, out _) == false;
            bool isTargetFree = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isOutsideFree && isTargetFree && WallFinder.IsHolding(world, target, wall, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.PassingOverhang, wall, wall, feet, feet, target);

            return true;
        }

        /// <summary>Спуск с передней грани карниза под его кромку: вниз, пока макушка не уйдёт под неё, и к стене.</summary>
        /// <remarks>
        /// Срабатывает, когда нижняя половина тела уже не касается стены, а верхняя ещё держится за кромку:
        /// иначе ноги искали бы опору в воздухе. Стена под кромкой должна быть ровно на блок глубже.
        /// </remarks>
        public static bool TryClimbUnderOverhang(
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
            bool isLowerHalfOnWall = WallFinder.IsTouching(world, feet, wall, halfWidth, lowerHalf);
            bool isUpperHalfOnWall = WallFinder.IsTouching(world, feet + math.up() * lowerHalf, wall, halfWidth, lowerHalf);

            if (isLowerHalfOnWall || isUpperHalfOnWall == false)
                return false;

            float lipBottom = LipBottomAbove(world, feet, wall, halfWidth, height);
            float3 toWall = WallFinder.DirectionOf(wall);
            float3 target = feet + toWall * ONE_BLOCK;
            target.y = math.min(feet.y, lipBottom - height - LIP_GAP);
            float3 belowLip = new float3(feet.x, target.y, feet.z);

            bool isDropFree = VoxelBox.IsBlocked(world, belowLip, halfWidth, height, out _, out _) == false;
            bool isTargetFree = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canHold = isDropFree && isTargetFree && WallFinder.IsHolding(world, target, wall, halfWidth, height);

            if (canHold == false)
                return false;

            StartTransition(ref climb, ClimbMode.PassingOverhang, wall, wall, feet, feet, target);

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
            ref ClimbState climb
        )
        {
            float3 awayFromWall = -WallFinder.DirectionOf(wall);
            float3 swung = feet + awayFromWall * settings.SlipDistance;
            bool isSwingFree = VoxelBox.IsBlocked(world, swung, halfWidth, height, out _, out _) == false;

            if (isSwingFree == false)
                return false;

            StartTransition(ref climb, ClimbMode.Slipping, wall, wall, feet, feet, swung);

            return true;
        }

        /// <summary>Высота нижней грани кромки, за которую держится верх тела: первый занятый слой перед ним снизу.</summary>
        private static float LipBottomAbove(IWorld world, float3 feet, ClimbWallSide wall, float halfWidth, float height)
        {
            int firstLayer = (int)math.floor(feet.y);
            int lastLayer = (int)math.floor(feet.y + height);

            for (int layer = firstLayer; layer <= lastLayer; layer++)
            {
                float3 slice = new float3(feet.x, layer, feet.z);

                if (WallFinder.IsTouching(world, slice, wall, halfWidth, ONE_BLOCK))
                    return layer;
            }

            return feet.y + height;
        }

        /// <summary>Половина прямого угла к боковой стене, ослабленная расстоянием до неё.</summary>
        private static float TurnTowardSide(
            IWorld world,
            float3 feet,
            ClimbWallSide wall,
            float3 direction,
            float halfWidth,
            float height,
            float reach
        )
        {
            ClimbWallSide side = WallFinder.SideOf(direction);

            if (TryMeasureSideWall(world, feet, side, halfWidth, height, reach, out float gap) == false)
                return 0f;

            float closeness = 1f - gap / reach;

            return WallFinder.TurnBetween(wall, side) * HALF * closeness;
        }

        private static void StartTransition(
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

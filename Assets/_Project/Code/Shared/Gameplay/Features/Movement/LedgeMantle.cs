using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Подтягивание на уступ: проверка, что наверху есть место, и запуск перехода на него.</summary>
    /// <remarks>
    /// Тело сначала поднимается на высоту уступа над своим местом, потом переходит вперёд на него —
    /// так оно не задевает край. Сам путь по тикам ведёт <see cref="ClimbTransition"/>.
    /// </remarks>
    public static class LedgeMantle
    {
        /// <summary>Насколько коробка заходит за край уступа, в метрах: стоять ровно на ребре нельзя.</summary>
        private const float OVER_THE_EDGE = 0.05f;

        /// <param name="maxHeight">Наибольшая высота верха уступа над ступнями, в метрах.</param>
        /// <param name="climb">Дополняется подтягиванием при успехе; при отказе не меняется.</param>
        public static bool TryStart(
            IWorld world,
            float3 feet,
            ClimbWallSide side,
            float halfWidth,
            float height,
            float maxHeight,
            uint tick,
            ref ClimbState climb
        )
        {
            float3 toWall = WallFinder.DirectionOf(side);
            bool hasLedge = LedgeFinder.TryFindAhead(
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

            float wallFace = WallFinder.FaceCoordinate(feet, side, halfWidth);
            float3 target = WallFinder.WithCoordinateAlong(feet, side, wallFace + WallFinder.SignOf(side) * (halfWidth + OVER_THE_EDGE));
            target.y = ledgeTop;

            bool isFreeOnLedge = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canStand = isFreeOnLedge && VoxelBox.IsSupported(world, target, halfWidth);

            if (canStand == false)
                return false;

            climb.Mode = ClimbMode.Mantling;
            climb.Wall = side;
            climb.FromWall = side;
            climb.TransitionStartedAtTick = tick;
            climb.TransitionFrom = feet;
            climb.TransitionVia = feet;
            climb.TransitionTo = target;

            return true;
        }
    }
}

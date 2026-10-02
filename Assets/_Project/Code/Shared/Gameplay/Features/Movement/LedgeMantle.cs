using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Подтягивание на уступ: проверка, что на нём есть место, и путь ступней по тикам.</summary>
    /// <remarks>
    /// Путь заранее проверен коробкой движения и выводится из тика начала, а не копится: переигрывание
    /// владельца и поза зрителя получают ту же точку. Сначала тело поднимается на высоту уступа
    /// над своим местом, потом переходит вперёд на него — так оно не задевает край.
    /// </remarks>
    public static class LedgeMantle
    {
        /// <summary>Насколько коробка заходит за край уступа, в метрах: стоять ровно на ребре нельзя.</summary>
        private const float OVER_THE_EDGE = 0.05f;

        /// <summary>Допуск, с которым передняя грань тела считается прижатой к стене.</summary>
        private const float FACE_TOLERANCE = 0.01f;

        /// <param name="climb">Дополняется подтягиванием при успехе; при отказе не меняется.</param>
        public static bool TryStart(
            IWorld world,
            float3 feet,
            ClimbWallSide side,
            float halfWidth,
            float height,
            ClimbSettings settings,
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
                settings.MantleMaxHeight,
                out float ledgeTop
            );

            if (hasLedge == false)
                return false;

            float3 target = FeetOnLedge(feet, toWall, halfWidth, ledgeTop);
            bool isFreeOnLedge = VoxelBox.IsBlocked(world, target, halfWidth, height, out _, out _) == false;
            bool canStand = isFreeOnLedge && VoxelBox.IsSupported(world, target, halfWidth);

            if (canStand == false)
                return false;

            climb.Mode = ClimbMode.Mantling;
            climb.Wall = side;
            climb.MantleStartedAtTick = tick;
            climb.MantleFrom = feet;
            climb.MantleTo = target;

            return true;
        }

        /// <summary>Ступни на этом тике подтягивания.</summary>
        /// <param name="isFinished">Тело уже стоит на уступе.</param>
        public static float3 FeetAt(ClimbState climb, uint tick, ClimbSettings settings, out bool isFinished)
        {
            uint elapsedTicks = tick - climb.MantleStartedAtTick + 1u;
            float progress = math.saturate(elapsedTicks / (float)settings.MantleTicks);
            float riseShare = settings.MantleRiseShare;
            float3 from = climb.MantleFrom;
            float3 to = climb.MantleTo;

            isFinished = progress >= 1f;

            if (progress <= riseShare)
            {
                float rise = progress / riseShare;

                return new float3(from.x, math.lerp(from.y, to.y, rise), from.z);
            }

            float forward = (progress - riseShare) / (1f - riseShare);

            return new float3(math.lerp(from.x, to.x, forward), to.y, math.lerp(from.z, to.z, forward));
        }

        /// <remarks>
        /// Грань стены — ближайшая целая координата перед телом: прижатое тело стоит гранью точно на ней,
        /// а щуп допускает зазор в несколько сантиметров.
        /// </remarks>
        private static float3 FeetOnLedge(float3 feet, float3 toWall, float halfWidth, float ledgeTop)
        {
            bool isAlongX = toWall.x != 0f;
            float sign = isAlongX ? toWall.x : toWall.z;
            float along = isAlongX ? feet.x : feet.z;
            float bodyFront = along + sign * halfWidth;
            float wallFace = sign > 0f
                ? math.ceil(bodyFront - FACE_TOLERANCE)
                : math.floor(bodyFront + FACE_TOLERANCE);
            float targetAlong = wallFace + sign * (halfWidth + OVER_THE_EDGE);

            return isAlongX
                ? new float3(targetAlong, ledgeTop, feet.z)
                : new float3(feet.x, ledgeTop, targetAlong);
        }
    }
}

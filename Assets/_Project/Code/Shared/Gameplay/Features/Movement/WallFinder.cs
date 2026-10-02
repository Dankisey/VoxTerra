using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Находит стену, в которую упирается тело, и отвечает, касается ли оно её ещё.</summary>
    /// <remarks>
    /// Грань вокселя всегда смотрит вдоль одной из осей, поэтому стена — одна из четырёх сторон,
    /// а не произвольная нормаль. Касание проверяется той же коробкой, что у движения
    /// (<see cref="VoxelBox"/>), сдвинутой к стене на щуп.
    /// </remarks>
    public static class WallFinder
    {
        /// <summary>Насколько тело сдвигается к стене, чтобы её нащупать, в метрах.</summary>
        public const float PROBE_DISTANCE = 0.05f;

        /// <summary>Какая доля движения должна идти в стену, чтобы тело в неё упиралось.</summary>
        private const float MIN_PUSH_SHARE = 0.35f;

        /// <summary>Сторона стены, в которую тело упирается движением; сильнейшая ось проверяется первой.</summary>
        public static bool TryFindPushedWall(
            IWorld world,
            float3 feet,
            float3 direction,
            float halfWidth,
            float height,
            out ClimbWallSide side
        )
        {
            ClimbWallSide alongX = direction.x > 0f ? ClimbWallSide.PositiveX : ClimbWallSide.NegativeX;
            ClimbWallSide alongZ = direction.z > 0f ? ClimbWallSide.PositiveZ : ClimbWallSide.NegativeZ;
            bool isXStronger = math.abs(direction.x) >= math.abs(direction.z);
            ClimbWallSide first = isXStronger ? alongX : alongZ;
            ClimbWallSide second = isXStronger ? alongZ : alongX;
            float firstPush = isXStronger ? math.abs(direction.x) : math.abs(direction.z);
            float secondPush = isXStronger ? math.abs(direction.z) : math.abs(direction.x);

            if (firstPush >= MIN_PUSH_SHARE && IsTouching(world, feet, first, halfWidth, height))
            {
                side = first;

                return true;
            }

            if (secondPush >= MIN_PUSH_SHARE && IsTouching(world, feet, second, halfWidth, height))
            {
                side = second;

                return true;
            }

            side = ClimbWallSide.None;

            return false;
        }

        public static bool IsTouching(IWorld world, float3 feet, ClimbWallSide side, float halfWidth, float height)
        {
            float3 probe = feet + DirectionOf(side) * PROBE_DISTANCE;

            return VoxelBox.IsBlocked(world, probe, halfWidth, height, out _, out _);
        }

        /// <summary>Единичный вектор от тела к стене.</summary>
        public static float3 DirectionOf(ClimbWallSide side)
        {
            switch (side)
            {
                case ClimbWallSide.PositiveX:
                    return new float3(1f, 0f, 0f);

                case ClimbWallSide.NegativeX:
                    return new float3(-1f, 0f, 0f);

                case ClimbWallSide.PositiveZ:
                    return new float3(0f, 0f, 1f);

                case ClimbWallSide.NegativeZ:
                    return new float3(0f, 0f, -1f);

                default:
                    return float3.zero;
            }
        }

        /// <summary>Курс тела лицом к стене, в радианах.</summary>
        public static float YawFacing(ClimbWallSide side)
        {
            float3 toWall = DirectionOf(side);

            return math.atan2(toWall.x, toWall.z);
        }
    }
}

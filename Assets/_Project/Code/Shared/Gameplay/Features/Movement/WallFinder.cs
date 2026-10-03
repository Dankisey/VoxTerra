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

        /// <summary>Допуск, с которым передняя грань тела считается прижатой к стене.</summary>
        private const float FACE_TOLERANCE = 0.01f;

        private const float HALF = 0.5f;
        private const float FULL_TURN = 2f * math.PI;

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

        /// <summary>Держится ли тело за стену руками: есть ли стена перед верхней половиной тела.</summary>
        /// <remarks>
        /// Касание всей коробкой засчитывало и кромку у макушки, и блок у ступней — тогда лазающий
        /// висел на воздухе. Держат руки, а они у верхней половины; ноги могут и свисать.
        /// </remarks>
        public static bool IsHolding(IWorld world, float3 feet, ClimbWallSide side, float halfWidth, float height)
        {
            float halfHeight = height * HALF;

            return IsTouching(world, feet + math.up() * halfHeight, side, halfWidth, halfHeight);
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

        /// <summary>Сторона, в которую смотрит горизонтальный вектор вдоль одной из осей.</summary>
        public static ClimbWallSide SideOf(float3 direction)
        {
            bool isAlongX = math.abs(direction.x) >= math.abs(direction.z);

            if (isAlongX)
                return direction.x > 0f ? ClimbWallSide.PositiveX : ClimbWallSide.NegativeX;

            return direction.z > 0f ? ClimbWallSide.PositiveZ : ClimbWallSide.NegativeZ;
        }

        /// <summary>+1 или −1: в какую сторону своей оси смотрит сторона.</summary>
        public static float SignOf(ClimbWallSide side)
        {
            return side == ClimbWallSide.PositiveX || side == ClimbWallSide.PositiveZ ? 1f : -1f;
        }

        /// <summary>Координата точки по оси этой стороны.</summary>
        public static float CoordinateAlong(float3 point, ClimbWallSide side)
        {
            return IsAlongX(side) ? point.x : point.z;
        }

        public static float3 WithCoordinateAlong(float3 point, ClimbWallSide side, float coordinate)
        {
            if (IsAlongX(side))
                point.x = coordinate;
            else
                point.z = coordinate;

            return point;
        }

        /// <summary>Координата грани стены перед телом по оси стороны.</summary>
        /// <remarks>
        /// Ближайшая целая координата перед передней гранью тела: прижатое тело стоит гранью точно
        /// на ней, а щуп допускает зазор в несколько сантиметров.
        /// </remarks>
        public static float FaceCoordinate(float3 feet, ClimbWallSide side, float halfWidth)
        {
            float sign = SignOf(side);
            float bodyFront = CoordinateAlong(feet, side) + sign * halfWidth;

            return sign > 0f
                ? math.ceil(bodyFront - FACE_TOLERANCE)
                : math.floor(bodyFront + FACE_TOLERANCE);
        }

        /// <summary>Курс тела лицом к стене, в радианах.</summary>
        public static float YawFacing(ClimbWallSide side)
        {
            float3 toWall = DirectionOf(side);

            return math.atan2(toWall.x, toWall.z);
        }

        /// <summary>Поворот корпуса от одной стены к другой по короткой дуге, в радианах.</summary>
        public static float TurnBetween(ClimbWallSide from, ClimbWallSide to)
        {
            float difference = YawFacing(to) - YawFacing(from);

            return difference - FULL_TURN * math.round(difference / FULL_TURN);
        }

        private static bool IsAlongX(ClimbWallSide side)
        {
            return side == ClimbWallSide.PositiveX || side == ClimbWallSide.NegativeX;
        }
    }
}

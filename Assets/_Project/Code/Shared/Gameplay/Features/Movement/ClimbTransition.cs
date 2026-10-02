using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Путь ступней и курс корпуса во время перехода у стены, по тикам с его начала.</summary>
    /// <remarks>
    /// Подтягивание идёт сначала вверх, потом вперёд; перелезание через карниз — сначала от стены,
    /// потом вверх; поворот у угла и срыв — прямо. Каждая часть разгоняется и тормозит (smoothstep):
    /// рывок с остановкой читается как усилие рук, ровный ход — как скольжение по рельсе.
    /// </remarks>
    public static class ClimbTransition
    {
        private const float FULL_TURN = 2f * math.PI;

        public static bool IsGoing(ClimbState climb)
        {
            return climb.Mode == ClimbMode.Mantling
                || climb.Mode == ClimbMode.Shifting
                || climb.Mode == ClimbMode.PassingOverhang
                || climb.Mode == ClimbMode.Slipping;
        }

        /// <summary>Доля пройденного перехода на этом тике, от 0 до 1.</summary>
        public static float ProgressAt(ClimbState climb, uint tick, ClimbSettings settings)
        {
            uint elapsedTicks = tick - climb.TransitionStartedAtTick + 1u;

            return math.saturate(elapsedTicks / (float)TicksOf(climb.Mode, settings));
        }

        /// <param name="isFinished">Переход закончен: тело в конечной точке.</param>
        public static float3 FeetAt(ClimbState climb, uint tick, ClimbSettings settings, out bool isFinished)
        {
            float progress = ProgressAt(climb, tick, settings);
            float3 from = climb.TransitionFrom;
            float3 to = climb.TransitionTo;

            isFinished = progress >= 1f;

            switch (climb.Mode)
            {
                case ClimbMode.Mantling:
                    return VerticalThenHorizontal(from, to, progress, settings.MantleRiseShare);

                case ClimbMode.PassingOverhang:
                    return HorizontalThenVertical(from, to, progress, settings.OverhangOutShare);

                default:
                    return math.lerp(from, to, math.smoothstep(0f, 1f, progress));
            }
        }

        /// <summary>Курс корпуса на этом тике перехода, от стены начала к стене конца по короткой дуге.</summary>
        public static float YawAt(ClimbState climb, uint tick, ClimbSettings settings)
        {
            float fromYaw = WallFinder.YawFacing(climb.FromWall);
            float difference = WallFinder.YawFacing(climb.Wall) - fromYaw;
            float shortestTurn = difference - FULL_TURN * math.round(difference / FULL_TURN);
            float eased = math.smoothstep(0f, 1f, ProgressAt(climb, tick, settings));

            return fromYaw + shortestTurn * eased;
        }

        private static int TicksOf(ClimbMode mode, ClimbSettings settings)
        {
            switch (mode)
            {
                case ClimbMode.Mantling:
                    return settings.MantleTicks;

                case ClimbMode.PassingOverhang:
                    return settings.OverhangTicks;

                case ClimbMode.Slipping:
                    return settings.SlipTicks;

                default:
                    return settings.ShiftTicks;
            }
        }

        private static float3 VerticalThenHorizontal(float3 from, float3 to, float progress, float verticalShare)
        {
            if (progress <= verticalShare)
            {
                float rise = math.smoothstep(0f, 1f, progress / verticalShare);

                return new float3(from.x, math.lerp(from.y, to.y, rise), from.z);
            }

            float forward = math.smoothstep(0f, 1f, (progress - verticalShare) / (1f - verticalShare));

            return new float3(math.lerp(from.x, to.x, forward), to.y, math.lerp(from.z, to.z, forward));
        }

        private static float3 HorizontalThenVertical(float3 from, float3 to, float progress, float horizontalShare)
        {
            if (progress <= horizontalShare)
            {
                float across = math.smoothstep(0f, 1f, progress / horizontalShare);

                return new float3(math.lerp(from.x, to.x, across), from.y, math.lerp(from.z, to.z, across));
            }

            float rise = math.smoothstep(0f, 1f, (progress - horizontalShare) / (1f - horizontalShare));

            return new float3(to.x, math.lerp(from.y, to.y, rise), to.z);
        }
    }
}

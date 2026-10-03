using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Путь ступней и курс корпуса во время перехода у стены, по тикам с его начала.</summary>
    /// <remarks>
    /// Подтягивание идёт сначала вверх, потом вперёд; перелезание через карниз наверх — сначала от
    /// стены, потом вверх, а спуск под него — сначала вниз, потом к стене. Поворот у угла идёт через
    /// точку излома: вдоль грани до ребра и вокруг него, а корпус за это время проходит диагональ.
    /// Каждая часть разгоняется и тормозит (smoothstep): рывок с остановкой читается как усилие рук,
    /// ровный ход — как скольжение по рельсе.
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

            return math.saturate(elapsedTicks / (float)TicksOf(climb, settings));
        }

        /// <param name="isFinished">Переход закончен: тело в конечной точке.</param>
        public static float3 FeetAt(ClimbState climb, uint tick, ClimbSettings settings, out bool isFinished)
        {
            float progress = ProgressAt(climb, tick, settings);
            float3 from = climb.TransitionFrom;
            float3 to = climb.TransitionTo;
            bool isGoingDown = to.y < from.y;

            isFinished = progress >= 1f;

            switch (climb.Mode)
            {
                case ClimbMode.Mantling:
                    return VerticalThenHorizontal(from, to, progress, settings.MantleRiseShare);

                case ClimbMode.PassingOverhang when isGoingDown:
                    return VerticalThenHorizontal(from, to, progress, 1f - settings.OverhangOutShare);

                case ClimbMode.PassingOverhang:
                    return HorizontalThenVertical(from, to, progress, settings.OverhangOutShare);

                case ClimbMode.Shifting:
                    return AlongBentPath(from, climb.TransitionVia, to, math.smoothstep(0f, 1f, progress));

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

        /// <summary>Сколько тиков подтягивание на уступ этой высоты над ступнями.</summary>
        /// <remarks>До шеи — быстро; выше тело тянут почти одни руки, и время растёт ровно до предела подтягивания.</remarks>
        public static int MantleTicksFor(float rise, ClimbSettings settings)
        {
            float highShare = math.saturate(math.unlerp(settings.HighMantleHeight, settings.MantleMaxHeight, rise));
            float ticks = math.lerp(settings.MantleTicks, settings.HighMantleTicks, highShare);

            return (int)math.round(ticks);
        }

        private static int TicksOf(ClimbState climb, ClimbSettings settings)
        {
            switch (climb.Mode)
            {
                case ClimbMode.Mantling:
                    return MantleTicksFor(climb.TransitionTo.y - climb.TransitionFrom.y, settings);

                case ClimbMode.PassingOverhang:
                    return settings.OverhangTicks;

                case ClimbMode.Slipping:
                    return settings.SlipTicks;

                default:
                    return settings.ShiftTicks;
            }
        }

        /// <summary>Точка на ломаной «начало — излом — конец» по доле её длины.</summary>
        private static float3 AlongBentPath(float3 from, float3 via, float3 to, float share)
        {
            float firstLength = math.distance(from, via);
            float totalLength = firstLength + math.distance(via, to);

            if (totalLength <= 0f)
                return to;

            float travelled = share * totalLength;

            if (travelled <= firstLength)
                return firstLength > 0f ? math.lerp(from, via, travelled / firstLength) : via;

            float secondLength = totalLength - firstLength;

            return math.lerp(via, to, (travelled - firstLength) / secondLength);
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

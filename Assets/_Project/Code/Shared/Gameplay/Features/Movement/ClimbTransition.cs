using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    /// <summary>Как продвигается переход у стены и где на нём тело: путь ступней и курс корпуса по пройденной доле.</summary>
    /// <remarks>
    /// Подтягивание, начавшись, идёт само. Остальные переходы продвигаются, только пока игрок держит
    /// их направление: отпустил — тело стоит где было, нажал обратное — идёт назад. Перелезание через
    /// карниз наверх идёт сначала от стены, потом вверх, спуск под него — сначала вниз, потом к стене;
    /// обход выгнутого угла — по ломаной через ребро. Подтягивание и части перелезания разгоняются
    /// и тормозят (smoothstep): рывок с остановкой читается как усилие рук.
    /// </remarks>
    public static class ClimbTransition
    {
        private const float NONE = 0f;
        private const float WHOLE = 1f;

        public static bool IsGoing(ClimbState climb)
        {
            return climb.Mode == ClimbMode.Mantling
                || climb.Mode == ClimbMode.Shifting
                || climb.Mode == ClimbMode.PassingOverhang
                || climb.Mode == ClimbMode.Slipping;
        }

        /// <summary>Доля перехода после этого тика по вводу игрока.</summary>
        /// <param name="moveAxis">Оси движения: X — вбок вдоль стены, Y — вверх.</param>
        public static float AdvancedProgress(ClimbState climb, float2 moveAxis, ClimbSettings settings)
        {
            float step = ProgressStep(climb, math.clamp(moveAxis, -WHOLE, WHOLE), settings);

            return math.saturate(climb.TransitionProgress + step);
        }

        /// <summary>Ступни на пройденной доле перехода.</summary>
        public static float3 FeetAt(ClimbState climb, ClimbSettings settings)
        {
            float progress = climb.TransitionProgress;
            float3 from = climb.TransitionFrom;
            float3 to = climb.TransitionTo;
            bool isGoingDown = to.y < from.y;

            switch (climb.Mode)
            {
                case ClimbMode.Mantling:
                    return VerticalThenHorizontal(from, to, progress, settings.MantleRiseShare);

                case ClimbMode.PassingOverhang when isGoingDown:
                    return PastOverhang(to, from, WHOLE - progress, settings);

                case ClimbMode.PassingOverhang:
                    return PastOverhang(from, to, progress, settings);

                case ClimbMode.Shifting:
                    return AlongBentPath(from, climb.TransitionVia, to, progress);

                default:
                    return math.lerp(from, to, math.smoothstep(NONE, WHOLE, progress));
            }
        }

        /// <summary>Курс корпуса на пройденной доле, от стены начала к стене конца по короткой дуге.</summary>
        public static float YawAt(ClimbState climb)
        {
            float turn = WallFinder.TurnBetween(climb.FromWall, climb.Wall);

            return WallFinder.YawFacing(climb.FromWall) + turn * climb.TransitionProgress;
        }

        /// <summary>Сколько тиков подтягивание на уступ этой высоты над ступнями.</summary>
        /// <remarks>До шеи — быстро; выше тело тянут почти одни руки, и время растёт ровно до предела подтягивания.</remarks>
        public static int MantleTicksFor(float rise, ClimbSettings settings)
        {
            float highShare = math.saturate(math.unlerp(settings.HighMantleHeight, settings.MantleMaxHeight, rise));
            float ticks = math.lerp(settings.MantleTicks, settings.HighMantleTicks, highShare);

            return (int)math.round(ticks);
        }

        /// <summary>В какую сторону вдоль прежней стены идёт обход угла: +1 — вправо, −1 — влево.</summary>
        public static float SidewaysSignOf(ClimbState climb)
        {
            float3 alongWall = math.cross(math.up(), WallFinder.DirectionOf(climb.FromWall));
            float3 firstLeg = climb.TransitionVia - climb.TransitionFrom;

            return math.dot(firstLeg, alongWall) >= 0f ? WHOLE : -WHOLE;
        }

        /// <remarks>
        /// Доля срыва под глубоким карнизом — наклон тела до горизонтали: растёт, пока игрок давит вверх,
        /// стоит без ввода и убывает вниз. Обход угла идёт со скоростью лазания вбок по длине ломаной.
        /// </remarks>
        private static float ProgressStep(ClimbState climb, float2 moveAxis, ClimbSettings settings)
        {
            switch (climb.Mode)
            {
                case ClimbMode.Mantling:
                    return WHOLE / MantleTicksFor(climb.TransitionTo.y - climb.TransitionFrom.y, settings);

                case ClimbMode.PassingOverhang:
                    bool isGoingUp = climb.TransitionTo.y >= climb.TransitionFrom.y;
                    float forward = isGoingUp ? moveAxis.y : -moveAxis.y;

                    return forward / settings.OverhangTicks;

                case ClimbMode.Slipping:
                    return moveAxis.y / settings.SlipTicks;

                case ClimbMode.Shifting:
                    float pathLength = math.distance(climb.TransitionFrom, climb.TransitionVia) + math.distance(climb.TransitionVia, climb.TransitionTo);
                    float sideways = moveAxis.x * SidewaysSignOf(climb);

                    return pathLength > 0f ? sideways * settings.ClimbSideSpeed * SimulationTime.TICK_DELTA / pathLength : WHOLE;

                default:
                    return NONE;
            }
        }

        /// <summary>Ступни на пути мимо карниза в блок: 0 — под ним у стены, 1 — на его передней грани.</summary>
        /// <remarks>
        /// Спуск — тот же путь в обратную сторону. Сначала тело собирается у стены и стоит на месте:
        /// руки коротки, чтобы держаться за карниз снизу. Потом рывком уходит от стены и поднимается.
        /// </remarks>
        private static float3 PastOverhang(float3 underLip, float3 onLipFace, float share, ClimbSettings settings)
        {
            float gather = settings.OverhangGatherShare;

            if (share <= gather)
                return underLip;

            float swing = (share - gather) / (WHOLE - gather);

            return HorizontalThenVertical(underLip, onLipFace, swing, settings.OverhangOutShare);
        }

        /// <summary>Точка на ломаной «начало — излом — конец» по доле её длины.</summary>
        private static float3 AlongBentPath(float3 from, float3 via, float3 to, float share)
        {
            float firstLength = math.distance(from, via);
            float secondLength = math.distance(via, to);
            float totalLength = firstLength + secondLength;

            if (totalLength <= 0f)
                return to;

            float travelled = share * totalLength;

            if (travelled <= firstLength)
                return firstLength > 0f ? math.lerp(from, via, travelled / firstLength) : via;

            return secondLength > 0f ? math.lerp(via, to, (travelled - firstLength) / secondLength) : to;
        }

        private static float3 VerticalThenHorizontal(float3 from, float3 to, float progress, float verticalShare)
        {
            if (progress <= verticalShare)
            {
                float rise = math.smoothstep(NONE, WHOLE, progress / verticalShare);

                return new float3(from.x, math.lerp(from.y, to.y, rise), from.z);
            }

            float forward = math.smoothstep(NONE, WHOLE, (progress - verticalShare) / (WHOLE - verticalShare));

            return new float3(math.lerp(from.x, to.x, forward), to.y, math.lerp(from.z, to.z, forward));
        }

        private static float3 HorizontalThenVertical(float3 from, float3 to, float progress, float horizontalShare)
        {
            if (progress <= horizontalShare)
            {
                float across = math.smoothstep(NONE, WHOLE, progress / horizontalShare);

                return new float3(math.lerp(from.x, to.x, across), from.y, math.lerp(from.z, to.z, across));
            }

            float rise = math.smoothstep(NONE, WHOLE, (progress - horizontalShare) / (WHOLE - horizontalShare));

            return new float3(to.x, math.lerp(from.y, to.y, rise), to.z);
        }
    }
}

using _Project.Code.Shared.EntitasCore;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.Movement
{
    public sealed class ClimbTransition
    {
        private const float NONE = 0f;
        private const float WHOLE = 1f;
        private readonly WallFinder _wallFinder;

        public ClimbTransition(WallFinder wallFinderDependency)
        {
            _wallFinder = wallFinderDependency;
        }

        public bool IsGoing(ClimbState climb)
        {
            return climb.Mode == ClimbMode.Mantling
                || climb.Mode == ClimbMode.WrappingCorner
                || climb.Mode == ClimbMode.PassingOverhang
                || climb.Mode == ClimbMode.Slipping;
        }

        public float AdvancedProgress(ClimbState climb, float2 moveAxis, ClimbSettings settings)
        {
            float step = ProgressStep(climb, math.clamp(moveAxis, -WHOLE, WHOLE), settings);

            return math.saturate(climb.TransitionProgress + step);
        }

        public float3 FeetAt(ClimbState climb, ClimbSettings settings)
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

                case ClimbMode.WrappingCorner:
                    return AlongBentPath(from, climb.TransitionVia, to, progress);

                default:
                    return math.lerp(from, to, math.smoothstep(NONE, WHOLE, progress));
            }
        }

        public float YawAt(ClimbState climb)
        {
            float turn = _wallFinder.TurnBetween(climb.FromWall, climb.Wall);

            return _wallFinder.YawFacing(climb.FromWall) + turn * climb.TransitionProgress;
        }

        public int MantleTicksFor(float rise, ClimbSettings settings)
        {
            float highShare = math.saturate(math.unlerp(settings.HighMantleHeight, settings.MantleMaxHeight, rise));
            float ticks = math.lerp(settings.MantleTicks, settings.HighMantleTicks, highShare);

            return (int)math.round(ticks);
        }

        public float SidewaysSignOf(ClimbState climb)
        {
            float3 alongWall = math.cross(math.up(), _wallFinder.DirectionOf(climb.FromWall));
            float3 firstLeg = climb.TransitionVia - climb.TransitionFrom;

            return math.dot(firstLeg, alongWall) >= 0f ? WHOLE : -WHOLE;
        }

        private float ProgressStep(ClimbState climb, float2 moveAxis, ClimbSettings settings)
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

                case ClimbMode.WrappingCorner:
                    float pathLength = math.distance(climb.TransitionFrom, climb.TransitionVia) + math.distance(climb.TransitionVia, climb.TransitionTo);
                    float sideways = moveAxis.x * SidewaysSignOf(climb);

                    return pathLength > 0f ? sideways * settings.ClimbSideSpeed * SimulationTime.TICK_DELTA / pathLength : WHOLE;

                default:
                    return NONE;
            }
        }

        private float3 PastOverhang(float3 underLip, float3 onLipFace, float share, ClimbSettings settings)
        {
            float gather = settings.OverhangGatherShare;

            if (share <= gather)
                return underLip;

            float swing = (share - gather) / (WHOLE - gather);

            return HorizontalThenVertical(underLip, onLipFace, swing, settings.OverhangOutShare);
        }

        private float3 AlongBentPath(float3 from, float3 via, float3 to, float share)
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

        private float3 VerticalThenHorizontal(float3 from, float3 to, float progress, float verticalShare)
        {
            if (progress <= verticalShare)
            {
                float rise = math.smoothstep(NONE, WHOLE, progress / verticalShare);

                return new float3(from.x, math.lerp(from.y, to.y, rise), from.z);
            }

            float forward = math.smoothstep(NONE, WHOLE, (progress - verticalShare) / (WHOLE - verticalShare));

            return new float3(math.lerp(from.x, to.x, forward), to.y, math.lerp(from.z, to.z, forward));
        }

        private float3 HorizontalThenVertical(float3 from, float3 to, float progress, float horizontalShare)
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

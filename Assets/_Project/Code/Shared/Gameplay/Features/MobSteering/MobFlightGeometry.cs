using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Высота воздушной цели и свободный вертикальный ход.</summary>
    public sealed class MobFlightGeometry
    {
        private const float HEIGHT_LOOK_AHEAD = 1f;
        private const float FULL_SPEED_SHARE = 1f;

        public bool IsBesideVerticalLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index, float flatDistance)
        {
            float verticalReach = math.max(MobPathMath.WAYPOINT_REACH, input.Species.PersonalSpaceRadius);
            bool isFlightPoint = input.HasFlight && waypoints[index].Move == PathMove.Fly;

            if (isFlightPoint == false || flatDistance > verticalReach)
                return false;

            bool endsVerticalLeg = index > 0 && IsVerticalLeg(waypoints[index - 1], waypoints[index]);

            if (endsVerticalLeg)
                return true;

            bool startsVerticalLeg = index + 1 < waypoints.Length && IsVerticalLeg(waypoints[index], waypoints[index + 1]);

            return startsVerticalLeg && HasVerticalRoom(input, waypoints[index + 1].Feet.y);
        }

        public bool IsOverVerticalLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            bool isFlightPoint = input.HasFlight && waypoints[index].Move == PathMove.Fly;

            if (isFlightPoint == false || IsVerticalLeg(waypoints[index - 1], waypoints[index]) == false)
                return false;

            float flatDistance = math.length(MobPathMath.Flat(waypoints[index].Feet - input.Position));

            return flatDistance <= MobPathMath.WAYPOINT_REACH && HasVerticalRoom(input, waypoints[index].Feet.y);
        }

        public float GoalHeightOf(in MobSteeringInput input)
        {
            if (input.HasFlight == false)
                return input.GoalPoint.y;

            if (input.HasLivingTarget)
                return input.IsGoalAtEnemy ? input.GoalPoint.y + input.Species.FlightNavigation.GoalHeightOffset : input.GoalPoint.y;

            bool hasEnd = input.HasPath && input.Waypoints != null && input.Waypoints.Length > 0;

            return hasEnd ? input.Waypoints[input.Waypoints.Length - 1].Feet.y : input.FlightTargetHeight;
        }

        public float LevelHeightOf(in MobSteeringInput input)
        {
            return input.HasFlight ? input.Species.FlightNavigation.LevelTolerance : MobPathMath.GROUND_LEVEL_HEIGHT;
        }

        /// <summary>Высота наклонного отрезка пути немного впереди тела: по ней полёт меняет высоту на ходу.</summary>
        /// <remarks>
        /// Цель — точка впереди, а не конец отрезка: иначе вертикаль набиралась бы быстрее горизонтали, и на
        /// пологом спуске тело ушло бы ниже проверенной прямой. Запас вперёд покрывает отставание разгона.
        /// </remarks>
        public float HeightAlongLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            float3 from = waypoints[index - 1].Feet;
            float3 to = waypoints[index].Feet;
            float3 leg = MobPathMath.Flat(to - from);
            float length = math.length(leg);

            if (length <= HEIGHT_LOOK_AHEAD)
                return to.y;

            float travelled = math.dot(MobPathMath.Flat(input.Position - from), leg / length) + HEIGHT_LOOK_AHEAD;

            return math.lerp(from.y, to.y, math.saturate(travelled / length));
        }

        /// <summary>Доля горизонтальной скорости, при которой вертикаль успевает за крутым отрезком; на пологом — вся.</summary>
        public float SpeedShareAlongLeg(in MobSteeringInput input, PathWaypoint[] waypoints, int index)
        {
            float3 from = waypoints[index - 1].Feet;
            float3 to = waypoints[index].Feet;
            float length = math.length(MobPathMath.Flat(to - from));
            float rise = math.abs(to.y - from.y);
            float neededVerticalSpeed = rise / math.max(length, math.EPSILON) * input.MoveSpeed;

            if (neededVerticalSpeed <= input.FlightVerticalSpeed)
                return FULL_SPEED_SHARE;

            return input.FlightVerticalSpeed / neededVerticalSpeed;
        }

        private bool HasVerticalRoom(in MobSteeringInput input, float toHeight)
        {
            float radius = input.Radius;
            float height = input.Height;
            float clearance = input.Species.FlightNavigation.GroundClearance;

            return FlightStepRules.HasVerticalRoom(input.World, input.Position, toHeight, radius, height, clearance);
        }

        /// <remarks>
        /// Почти отвесный наклонный ход — тоже вертикаль: сдвиг по горизонтали в пределах точки пути рулёжка не
        /// ведёт, иначе нормированный остаток в сантиметры разворачивал бы корпус каждый тик.
        /// </remarks>
        private bool IsVerticalLeg(PathWaypoint from, PathWaypoint to)
        {
            bool isFlight = from.Move == PathMove.Fly && to.Move == PathMove.Fly;
            bool isOverOnePoint = math.length(MobPathMath.Flat(to.Feet - from.Feet)) <= MobPathMath.WAYPOINT_REACH;
            bool changesHeight = math.abs(to.Feet.y - from.Feet.y) > math.EPSILON;

            return isFlight && isOverOnePoint && changesHeight;
        }

    }
}

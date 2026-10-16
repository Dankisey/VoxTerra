using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Следование воздушному пути с учётом высоты и частичного конца.</summary>
    public sealed class FlyingMobPathFollower
    {
        private const float PARTIAL_FLIGHT_END_REACH = 0.01f;
        private const float FULL_SPEED_SHARE = 1f;
        private readonly MobPathProgress _progress;
        private readonly MobFlightGeometry _flight;

        public FlyingMobPathFollower(MobPathProgress progress, MobFlightGeometry flight)
        {
            _progress = progress;
            _flight = flight;
        }

        public bool TryFollow(
            in MobSteeringInput input,
            ref MobSteeringResult result,
            out float3 heading,
            out bool needsRunUp,
            out float maxSpeedShare
        )
        {
            heading = float3.zero;
            needsRunUp = false;
            maxSpeedShare = FULL_SPEED_SHARE;

            if (input.HasPath == false || input.Waypoints == null || input.Waypoints.Length == 0)
                return false;

            float3 position = input.Position;
            bool isPartialFlight = input.PathReachesGoal == false && input.PathFailure == PathFailure.NodeLimit;
            float endReach = isPartialFlight ? PARTIAL_FLIGHT_END_REACH : MobPathMath.WAYPOINT_REACH;
            _progress.Advance(input, _flight.LevelHeightOf(input), endReach, ref result);

            if (result.WaypointIndex >= input.Waypoints.Length)
            {
                // Пути до самой цели нет — ближе подойти нельзя, и стоящий у края не застрял: искать заново незачем,
                // пока цель не сдвинется. Путь есть — последний отрезок прямо к цели, она могла сдвинуться.
                if (input.PathReachesGoal == false)
                {
                    // Короткий воздушный путь ограничен бюджетом, а не непроходимостью: нужен следующий поиск.
                    if (input.PathFailure == PathFailure.NodeLimit)
                        return false;

                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                float3 towardsGoal = MobPathMath.Flat(input.GoalPoint - position);
                float flatDistance = math.length(towardsGoal);
                bool isWithinStop = flatDistance <= input.GoalStopDistance;
                bool isFlightAtGoalHeight = math.abs(_flight.GoalHeightOf(input) - position.y) <= input.Species.FlightNavigation.LevelTolerance;

                // Цель в воздухе путь опускает до земли под ней: стоящий под ней по горизонтали уже пришёл,
                // иначе он ждал бы той же высоты вечно.
                if (isWithinStop && isFlightAtGoalHeight)
                {
                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                // Летун над точкой, но не на её высоте, меняет только высоту: у ожидания остановка нулевая, и
                // нормированный остаток в сантиметры разворачивал бы корпус каждый тик.
                bool holdsAboveGoal = isFlightAtGoalHeight == false && flatDistance <= math.max(input.GoalStopDistance, MobPathMath.WAYPOINT_REACH);

                if (isWithinStop || holdsAboveGoal)
                    return false;

                heading = math.normalizesafe(towardsGoal);

                return true;
            }

            int index = result.WaypointIndex;
            float3 aim = _progress.AimAlongPath(input, input.Waypoints, index);

            // Уводящий от угла курс идёт к пройденной точке на её высоте; по отрезку высота меняется на ходу.
            bool followsLeg = math.all(aim == input.Waypoints[index].Feet);

            if (input.Waypoints[index].Move == PathMove.Fly)
            {
                result.ChangesFlightHeight = true;
                result.FlightHeight = followsLeg ? _flight.HeightAlongLeg(input, input.Waypoints, index) : aim.y;
                maxSpeedShare = followsLeg ? _flight.SpeedShareAlongLeg(input, input.Waypoints, index) : FULL_SPEED_SHARE;
            }

            bool isOverVerticalLeg = _flight.IsOverVerticalLeg(input, input.Waypoints, index);
            heading = isOverVerticalLeg ? float3.zero : math.normalizesafe(MobPathMath.Flat(aim - position));
            needsRunUp = _progress.IsJumpAhead(input.Waypoints, index) && _progress.IsAtTakeoffLevel(input, input.Waypoints, index);
            _progress.RequestJumpAtTakeoff(input, input.Waypoints, index, ref result);

            return true;
        }

    }
}

using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Следование наземному пути и запрос отрыва.</summary>
    public sealed class GroundMobPathFollower
    {
        private readonly MobPathProgress _progress;

        public GroundMobPathFollower(MobPathProgress progress)
        {
            _progress = progress;
        }

        public bool TryFollow(
            in MobSteeringInput input,
            ref MobSteeringResult result,
            out float3 heading,
            out bool needsRunUp
        )
        {
            heading = float3.zero;
            needsRunUp = false;

            if (input.HasPath == false || input.Waypoints == null || input.Waypoints.Length == 0)
                return false;

            float3 position = input.Position;
            float endReach = MobPathMath.WAYPOINT_REACH;
            _progress.Advance(input, MobPathMath.GROUND_LEVEL_HEIGHT, endReach, ref result);

            if (result.WaypointIndex >= input.Waypoints.Length)
            {
                // Пути до самой цели нет — ближе подойти нельзя, и стоящий у края не застрял: искать заново незачем,
                // пока цель не сдвинется. Путь есть — последний отрезок прямо к цели, она могла сдвинуться.
                if (input.PathReachesGoal == false)
                {
                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                float3 towardsGoal = MobPathMath.Flat(input.GoalPoint - position);
                float flatDistance = math.length(towardsGoal);
                bool isWithinStop = flatDistance <= input.GoalStopDistance;

                // Цель в воздухе путь опускает до земли под ней: стоящий под ней по горизонтали уже пришёл,
                // иначе он ждал бы той же высоты вечно.
                if (isWithinStop)
                {
                    result.IsArrived = true;
                    _progress.ResetProgress(input, ref result);

                    return false;
                }

                heading = math.normalizesafe(towardsGoal);

                return true;
            }

            int index = result.WaypointIndex;
            float3 aim = _progress.AimAlongPath(input, input.Waypoints, index);

            heading = math.normalizesafe(MobPathMath.Flat(aim - position));
            needsRunUp = _progress.IsJumpAhead(input.Waypoints, index) && _progress.IsAtTakeoffLevel(input, input.Waypoints, index);
            _progress.RequestJumpAtTakeoff(input, input.Waypoints, index, ref result);

            return true;
        }

    }
}

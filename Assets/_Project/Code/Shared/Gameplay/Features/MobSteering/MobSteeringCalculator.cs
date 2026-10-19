using _Project.Code.Shared.Navigation;
using Unity.Mathematics;

namespace _Project.Code.Shared.Gameplay.Features.MobSteering
{
    /// <summary>Сводит расчёты пути и скорости в единый результат тика.</summary>
    public sealed class MobSteeringCalculator
    {
        private const float ARRIVAL_MIN_SHARE = 0.15f;
        /// <summary>Без предела сверху: долю задаёт поведение, торнадо гонится быстрее обычной ходьбы.</summary>
        private const float NO_SPEED_SHARE_LIMIT = float.PositiveInfinity;
        private readonly MobFlightGeometry _flightGeometry;
        private readonly MobPathProgress _progress;
        private readonly MobPathRequests _requests;
        private readonly MobSteeringSpeed _speed;
        private readonly GroundMobPathFollower _ground;
        private readonly FlyingMobPathFollower _flying;

        public MobSteeringCalculator()
        {
            _flightGeometry = new MobFlightGeometry();
            _progress = new MobPathProgress(_flightGeometry);
            _requests = new MobPathRequests(_flightGeometry);
            _speed = new MobSteeringSpeed();
            _ground = new GroundMobPathFollower(_progress);
            _flying = new FlyingMobPathFollower(_progress, _flightGeometry);
        }

        public MobSteeringResult Calculate(in MobSteeringInput input, MobSteeringResult result)
        {
            Steer(input, ref result, out float3 heading, out float wantedShare, out float maxShare);
            _speed.Apply(input, heading, wantedShare, maxShare, ref result);

            return result;
        }

        private void Steer(
            in MobSteeringInput input,
            ref MobSteeringResult result,
            out float3 heading,
            out float wantedShare,
            out float maxShare
        )
        {
            heading = float3.zero;
            wantedShare = 0f;
            maxShare = NO_SPEED_SHARE_LIMIT;

            if (input.HasGoal == false)
            {
                result.IsArrived = false;
                _progress.ResetProgress(input, ref result);

                return;
            }

            float3 position = input.Position;
            float distanceToGoal = math.length(MobPathMath.Flat(input.GoalPoint - position));
            float stopDistance = result.IsArrived ? input.GoalStopDistance + input.Species.RestartMargin : input.GoalStopDistance;
            float levelHeight = _flightGeometry.LevelHeightOf(input);
            float goalHeight = _flightGeometry.GoalHeightOf(input);

            // В прыжке не «пришёл»: на взлёте к уступу волк оказывается на уровне цели и иначе остановился бы
            // в воздухе, упал обратно и прыгнул снова.
            bool isStanding = input.IsGrounded || input.IsSwimming || input.HasFlight;
            // Частичная высота ещё не цель дома: ранний «пришёл» выключил бы следующий запрос и оставил тело наверху.
            // До первого воздушного пути текущая TargetHeight тоже не доказывает высоту новой цели.
            bool canFinishFlight = input.HasFlight == false || (input.HasPath && input.PathFailure != PathFailure.NodeLimit);
            bool isAtGoal = isStanding && canFinishFlight && distanceToGoal <= stopDistance && math.abs(goalHeight - position.y) <= levelHeight;

            if (isAtGoal)
            {
                result.IsArrived = true;
                _progress.ResetProgress(input, ref result);

                return;
            }

            result.IsArrived = false;
            result.FollowsPath = true;
            _requests.RequestPathIfNeeded(input, ref result);

            bool needsRunUp;
            bool followsPath = input.HasFlight
                ? _flying.TryFollow(input, ref result, out heading, out needsRunUp, out maxShare)
                : _ground.TryFollow(input, ref result, out heading, out needsRunUp);

            if (followsPath == false)
                return;

            // Цель на уступе бывает ближе дистанции торможения, а прыжок на скорости торможения не долетает
            // до верха. Прыжку нужен разбег.
            float brakingShare = math.saturate((distanceToGoal - input.GoalStopDistance) / math.max(input.Species.BrakingDistance, math.EPSILON));
            float goalShare = needsRunUp ? 1f : math.max(brakingShare, ARRIVAL_MIN_SHARE);
            wantedShare = input.GoalSpeedShare * goalShare;
        }

    }
}

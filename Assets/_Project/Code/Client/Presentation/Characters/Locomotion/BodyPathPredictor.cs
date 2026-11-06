using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    // Steps are aimed where the body will be, so the shown body motion is smoothed across simulation ticks first.
    public sealed class BodyPathPredictor
    {
        private const float HALF = 0.5f;
        private const float MIN_TRAVEL_SPEED = 0.05f;

        private readonly FootMotionMath _footMotionMath;
        private float3 _velocity;
        private float _turnRate;
        private float _travelTurnRate;
        private float _travelYaw;
        private bool _hasTravelYaw;

        public BodyPathPredictor(FootMotionMath footMotionMathDependency)
        {
            _footMotionMath = footMotionMathDependency;
        }

        public float3 Velocity => _velocity;

        public float Speed => math.length(_velocity);

        public float TurnRate => _turnRate;

        public bool IsTravelling => math.lengthsq(_velocity) > MIN_TRAVEL_SPEED * MIN_TRAVEL_SPEED;

        public void Observe(float3 velocity, float turnRate, float deltaTime, LegAnimationSettings legs)
        {
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            _velocity = _footMotionMath.SmoothedTowards(_velocity, horizontal, deltaTime, legs.PredictionTimeConstant);
            _turnRate = _footMotionMath.SmoothedScalar(_turnRate, turnRate, deltaTime, legs.PredictionTimeConstant);

            UpdateTravelTurn(deltaTime, legs);
        }

        public void Reset()
        {
            _velocity = float3.zero;
            _turnRate = 0f;
            _travelTurnRate = 0f;
            _hasTravelYaw = false;
        }

        // The body moves along a circle while its path keeps turning; the chord of that circle is shorter than the straight line.
        public float3 ShiftOver(float seconds, LegAnimationSettings legs)
        {
            float3 straight = _velocity * seconds;
            float pathTurn = LimitedTurn(_travelTurnRate * seconds, legs);

            if (math.abs(pathTurn) <= math.EPSILON)
                return straight;

            float halfTurn = pathTurn * HALF;
            float chordShare = math.sin(halfTurn) / halfTurn;

            return math.mul(quaternion.RotateY(halfTurn), straight * chordShare);
        }

        // A body that turns to face its travel stops turning once it faces it, however fast it is turning now.
        public float BodyTurnOver(float seconds, float bodyYaw, bool turnsToTravel, LegAnimationSettings legs)
        {
            float turn = LimitedTurn(_turnRate * seconds, legs);

            if (turnsToTravel == false || IsTravelling == false)
                return turn;

            float travelYawThen = _travelYaw + LimitedTurn(_travelTurnRate * seconds, legs);
            float gapToTravel = _footMotionMath.WrappedAngle(travelYawThen - bodyYaw);
            bool isTurningTowardTravel = gapToTravel * turn > 0f;

            if (isTurningTowardTravel == false)
                return turn;

            return math.sign(turn) * math.min(math.abs(turn), math.abs(gapToTravel));
        }

        private void UpdateTravelTurn(float deltaTime, LegAnimationSettings legs)
        {
            if (IsTravelling == false)
            {
                _hasTravelYaw = false;
                _travelTurnRate = _footMotionMath.SmoothedScalar(_travelTurnRate, 0f, deltaTime, legs.TravelTurnTimeConstant);

                return;
            }

            float travelYaw = math.atan2(_velocity.x, _velocity.z);
            bool canMeasureTurn = _hasTravelYaw && deltaTime > 0f;
            float measuredTurnRate = canMeasureTurn ? _footMotionMath.WrappedAngle(travelYaw - _travelYaw) / deltaTime : 0f;

            _travelYaw = travelYaw;
            _hasTravelYaw = true;
            _travelTurnRate = _footMotionMath.SmoothedScalar(_travelTurnRate, measuredTurnRate, deltaTime, legs.TravelTurnTimeConstant);
        }

        private float LimitedTurn(float turn, LegAnimationSettings legs)
        {
            float limit = math.radians(legs.MaxPredictedTurnDegrees);

            return math.clamp(turn, -limit, limit);
        }
    }
}

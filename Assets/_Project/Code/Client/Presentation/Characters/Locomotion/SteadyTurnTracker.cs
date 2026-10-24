using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class SteadyTurnTracker
    {
        private const float NO_TURN = 0f;

        private float _smoothedTurnRate;
        private readonly FootMotionMath _footMotionMath;

        public SteadyTurnTracker(FootMotionMath footMotionMathDependency)
        {
            _footMotionMath = footMotionMathDependency;
        }

        public float TurnRate { get; private set; }

        public void Track(float turnRate, float deltaTime, float timeConstant)
        {
            _smoothedTurnRate = _footMotionMath.SmoothedScalar(_smoothedTurnRate, turnRate, deltaTime, timeConstant);

            bool isTurningTheSameWay = _smoothedTurnRate * turnRate > NO_TURN;

            if (isTurningTheSameWay == false)
            {
                TurnRate = NO_TURN;

                return;
            }

            float steadySpeed = math.min(math.abs(turnRate), math.abs(_smoothedTurnRate));
            TurnRate = math.sign(turnRate) * steadySpeed;
        }

        public void Reset()
        {
            _smoothedTurnRate = NO_TURN;
            TurnRate = NO_TURN;
        }
    }
}

using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Скорость разворота корпуса, которую шагатель вправе продлить вперёд: та, что держится, а не рывок одного кадра.</summary>
    /// <remarks>
    /// Водитель доворачивает курс рывками: поправка на два градуса — кадр на 120°/с, и продлённая до середины
    /// опоры она ставила шаг под разворот на 36°. Сглаженная скорость рывок не пропускает, но отстаёт, поэтому
    /// берётся меньшая по модулю из двух, а при разных знаках — ноль.
    /// </remarks>
    public sealed class SteadyTurnTracker
    {
        private const float NO_TURN = 0f;

        private float _smoothedTurnRate;

        /// <summary>Радианы в секунду, знак — сторона разворота.</summary>
        public float TurnRate { get; private set; }

        public void Track(float turnRate, float deltaTime, float timeConstant)
        {
            _smoothedTurnRate = FootStepper.SmoothedScalar(_smoothedTurnRate, turnRate, deltaTime, timeConstant);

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

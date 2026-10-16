using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    /// <remarks>
    /// Без него шагатель видел скорость тела скачками и дёргал ноги. Отстаёт на тик, как смузер владельца: иначе
    /// пришлось бы гадать о чужом вводе.
    /// </remarks>
    public sealed class RigSmoothing
    {
        /// <summary>Дальше этого скачка положение ставится сразу: респавн — не движение. То же число, что в префабе.</summary>
        private const float TELEPORT_DISTANCE = 3f;

        private float3 _previousPosition;
        private quaternion _previousRotation;
        private float3 _currentPosition;
        private quaternion _currentRotation;
        private uint _sampledTick;
        private bool _hasSample;

        public bool HasSample => _hasSample;

        /// <summary>В пределах тика ничего не делает.</summary>
        public void Sample(uint tick, float3 position, quaternion rotation)
        {
            bool isSameTick = _hasSample && tick == _sampledTick;

            if (isSameTick)
                return;

            _previousPosition = _hasSample ? _currentPosition : position;
            _previousRotation = _hasSample ? _currentRotation : rotation;
            _currentPosition = position;
            _currentRotation = rotation;
            _sampledTick = tick;
            _hasSample = true;

            bool isOrdinaryMove = math.distance(_previousPosition, _currentPosition) <= TELEPORT_DISTANCE;

            if (isOrdinaryMove)
                return;

            _previousPosition = _currentPosition;
            _previousRotation = _currentRotation;
        }

        public float3 PositionAt(float alpha)
        {
            return math.lerp(_previousPosition, _currentPosition, math.saturate(alpha));
        }

        public quaternion RotationAt(float alpha)
        {
            return math.slerp(_previousRotation, _currentRotation, math.saturate(alpha));
        }

        public void Reset()
        {
            _hasSample = false;
        }
    }
}

using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Rig
{
    public sealed class RigSmoothing
    {
        private const float TELEPORT_DISTANCE = 3f;

        private float3 _previousPosition;
        private quaternion _previousRotation;
        private float3 _currentPosition;
        private quaternion _currentRotation;
        private uint _sampledTick;
        private bool _hasSample;

        public bool HasSample => _hasSample;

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

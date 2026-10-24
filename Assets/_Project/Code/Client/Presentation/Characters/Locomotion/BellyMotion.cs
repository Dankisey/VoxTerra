using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class BellyMotion
    {
        private const float MAX_STEP_SECONDS = 1f / 120f;
        private const float NO_TIME = 0f;

        private float _offset;
        private float _speed;
        private float _previousHipsHeight;
        private bool _hasPreviousHipsHeight;

        public float Offset => _offset;

        public void Advance(float hipsHeight, float scale, float deltaTime, BellyAnimationSettings settings)
        {
            float hipsMove = hipsHeight - _previousHipsHeight;
            bool canMeasure = _hasPreviousHipsHeight && deltaTime > NO_TIME;
            bool isTeleport = canMeasure && math.abs(hipsMove) > settings.TeleportDistance * scale;

            _previousHipsHeight = hipsHeight;
            _hasPreviousHipsHeight = true;

            if (canMeasure == false || isTeleport)
            {
                _offset = 0f;
                _speed = 0f;

                return;
            }

            float hipsSpeed = hipsMove / deltaTime;
            float maxOffset = settings.MaxOffset * scale;
            int steps = (int)math.ceil(deltaTime / MAX_STEP_SECONDS);
            float step = deltaTime / steps;
            float angularSpeed = 2f * math.PI * settings.SwingsPerSecond;

            for (int i = 0; i < steps; i++)
            {
                float lagSpeed = _speed - hipsSpeed;
                float pull = -angularSpeed * angularSpeed * _offset - 2f * settings.Damping * angularSpeed * lagSpeed;
                _speed += pull * step;
                _offset += (_speed - hipsSpeed) * step;
            }

            bool isAtLimit = math.abs(_offset) > maxOffset;

            // Match hip speed at the limit so the spring cannot store hidden velocity.
            if (isAtLimit)
            {
                _offset = math.clamp(_offset, -maxOffset, maxOffset);
                _speed = hipsSpeed;
            }
        }

        public void Reset()
        {
            _offset = 0f;
            _speed = 0f;
            _hasPreviousHipsHeight = false;
        }
    }
}

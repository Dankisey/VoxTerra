using UnityEngine;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Короткий толчок камеры локального игрока от полученного удара.</summary>
    public sealed class CameraKick
    {
        private const float YAW_SHARE = 0.35f;

        private float _startedAtTime;
        private float _durationSeconds;
        private float _pitchDegrees;
        private float _yawDegrees;

        private bool IsActive => _durationSeconds > 0f;

        public void Start(float horizontalSign, float degrees, float durationSeconds, float time)
        {
            _startedAtTime = time;
            _durationSeconds = durationSeconds;
            _pitchDegrees = -degrees;
            _yawDegrees = -horizontalSign * degrees * YAW_SHARE;
        }

        public Quaternion ApplyTo(Quaternion rotation, float time)
        {
            if (IsActive == false)
                return rotation;

            float elapsed = time - _startedAtTime;

            if (elapsed >= _durationSeconds)
            {
                _durationSeconds = 0f;

                return rotation;
            }

            float fadingWeight = 1f - Mathf.Clamp01(elapsed / _durationSeconds);
            float weight = fadingWeight * fadingWeight;
            Quaternion offset = Quaternion.Euler(_pitchDegrees * weight, _yawDegrees * weight, 0f);

            return rotation * offset;
        }
    }
}

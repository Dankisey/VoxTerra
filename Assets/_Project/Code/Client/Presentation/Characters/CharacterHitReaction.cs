using _Project.Code.Client.Presentation.Combat;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Клиентская реакция персонажа на удар: hit-stop, короткий наклон корпуса и цветовая вспышка.</summary>
    /// <remarks>
    /// Только картинка, без игрового прерывания. Наклон и вспышка идут одной дугой синуса за время реакции;
    /// у толчка без урона вспышки нет — красный означает ровно «мне прошёл урон».
    /// </remarks>
    public sealed class CharacterHitReaction
    {
        private const float NO_FLASH = 0f;
        private const float FINISHED = 1f;

        private float _hitStopUntilTime;
        private float _startedAtTime;
        private float _endsAtTime;
        private float _leanDegrees;
        private float _flashPeak;
        private Vector3 _direction;
        private Color _flashColor;
        private bool _isReacting;

        public Color FlashColor => _flashColor;

        /// <summary>Замораживает только кости атакующего; сеть и чужой мир продолжают идти.</summary>
        public void ApplyHitStop(float now, float durationSeconds)
        {
            _hitStopUntilTime = Mathf.Max(_hitStopUntilTime, now + Mathf.Max(0f, durationSeconds));
        }

        public bool IsHitStopped(float now)
        {
            return now < _hitStopUntilTime;
        }

        public void StartWithFlash(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            float flashPeak = settings == null ? NO_FLASH : settings.FlashPeak;
            Start(direction, now, settings, flashPeak);
        }

        public void StartWithoutFlash(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            Start(direction, now, settings, NO_FLASH);
        }

        public bool TryGetLean(float now, out Vector3 direction, out float leanDegrees)
        {
            direction = _direction;
            leanDegrees = 0f;

            bool isOver = _isReacting == false || now >= _endsAtTime;

            if (isOver)
                return false;

            leanDegrees = PulseAt(now) * _leanDegrees;

            return leanDegrees > 0f;
        }

        /// <summary>Сила вспышки на этот кадр. <c>false</c> — реакции нет вовсе. Кончившуюся реакцию гасит.</summary>
        public bool TryGetFlash(float now, out float weight)
        {
            weight = NO_FLASH;

            if (_isReacting == false)
                return false;

            weight = now < _endsAtTime ? PulseAt(now) * _flashPeak : NO_FLASH;

            if (now >= _endsAtTime)
                _isReacting = false;

            return true;
        }

        private void Start(Vector3 direction, float now, CombatFeedbackSettings settings, float flashPeak)
        {
            if (settings == null)
                return;

            _startedAtTime = now;
            _endsAtTime = now + settings.ReactionSeconds;
            _leanDegrees = settings.ReactionLeanDegrees;
            _direction = direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : Vector3.forward;
            _flashPeak = flashPeak;
            _flashColor = settings.FlashColor;
            _isReacting = true;
        }

        /// <summary>Дуга синуса по доле реакции: от нуля к единице посередине и обратно к нулю.</summary>
        private float PulseAt(float now)
        {
            float duration = _endsAtTime - _startedAtTime;
            float progress = duration <= Mathf.Epsilon
                ? FINISHED
                : Mathf.Clamp01((now - _startedAtTime) / duration);

            return Mathf.Sin(progress * Mathf.PI);
        }
    }
}

using TMPro;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Цифра урона над целью: всплывает, смотрит в камеру и гаснет.</summary>
    public sealed class DamageNumber
    {
        private const float SCALE = 0.22f;
        private const float FONT_SIZE = 5f;
        private const int SORTING_ORDER = 50;

        private static readonly Color TextColor = new Color(1f, 0.72f, 0.08f, 1f);

        private readonly GameObject _object;
        private readonly TextMeshPro _text;
        private readonly float _lifetime;
        private readonly float _rise;
        private readonly Vector3 _startPosition;

        private float _age;

        public DamageNumber(CombatFeedbackKey key, float amount, Vector3 position, float lifetime, float rise)
        {
            Key = key;
            _lifetime = Mathf.Max(Mathf.Epsilon, lifetime);
            _rise = Mathf.Max(0f, rise);
            _startPosition = position;

            _object = new GameObject("CombatDamageNumber");
            _object.transform.position = position;
            _object.transform.localScale = Vector3.one * SCALE;

            _text = _object.AddComponent<TextMeshPro>();
            _text.fontSize = FONT_SIZE;
            _text.alignment = TextAlignmentOptions.Center;
            _text.fontStyle = FontStyles.Bold;
            _text.color = TextColor;
            _text.sortingOrder = SORTING_ORDER;

            ShowAmount(amount);
        }

        /// <summary>Попадание, которое показывает цифра: по нему её находит поправка от сервера.</summary>
        public CombatFeedbackKey Key { get; }

        public void ShowAmount(float amount)
        {
            int shownAmount = Mathf.RoundToInt(amount);
            _text.text = shownAmount.ToString();
        }

        /// <summary>Возвращает <c>false</c>, когда цифра догорела.</summary>
        public bool Advance(float deltaTime, Transform cameraTransform)
        {
            _age += Mathf.Max(0f, deltaTime);

            float progress = Mathf.Clamp01(_age / _lifetime);
            Color color = _text.color;
            color.a = 1f - progress;
            _text.color = color;
            _object.transform.position = _startPosition + Vector3.up * (_rise * progress);

            if (cameraTransform != null)
                _object.transform.rotation = cameraTransform.rotation;

            return _age < _lifetime;
        }

        public void Destroy()
        {
            Object.Destroy(_object);
        }
    }
}

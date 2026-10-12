using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <remarks>Дочерний объект арматуры: он едет со сглаживанием тела и масштабом формы и уничтожается вместе с ним.</remarks>
    public sealed class GliderWing
    {
        /// <summary>Сложенное крыло не сжимается в ноль: нулевой масштаб ломает нормали.</summary>
        private const float FOLDED_SPAN_SHARE = 0.05f;

        private readonly GameObject _object;

        public GliderWing(GameObject wingObject)
        {
            _object = wingObject;
        }

        /// <param name="unfoldShare">Доля размаха: 0 — сложено вдоль тела, 1 — раскрыто.</param>
        public void Place(Vector3 position, Quaternion rotation, float unfoldShare, float modelScale)
        {
            if (_object == null)
                return;

            float spanShare = Mathf.Max(unfoldShare, FOLDED_SPAN_SHARE);
            float parentScale = _object.transform.parent == null ? 1f : _object.transform.parent.lossyScale.y;

            _object.SetActive(true);
            _object.transform.SetPositionAndRotation(position, rotation);
            _object.transform.localScale = new Vector3(spanShare, 1f, 1f) * (modelScale / parentScale);
        }

        public void Hide()
        {
            if (_object != null)
                _object.SetActive(false);
        }

        public void Destroy()
        {
            if (_object != null)
                Object.Destroy(_object);
        }
    }
}

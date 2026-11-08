using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    // Claws come out with any visible action and stay out for a hold after it, like a blade drawn for a combo.
    public sealed class ClawMotion
    {
        private const float FULL_SHARE = 1f;
        private const float NO_SHARE = 0f;

        private float _holdLeftSeconds;

        public float OutShare { get; private set; }

        public float SizeOf(ClawSettings settings)
        {
            return Mathf.Lerp(settings.RestSize, FULL_SHARE, OutShare);
        }

        public void Advance(bool isActing, float deltaTime, ClawSettings settings)
        {
            _holdLeftSeconds = isActing ? settings.HoldSeconds : Mathf.Max(NO_SHARE, _holdLeftSeconds - deltaTime);
            bool isOut = isActing || _holdLeftSeconds > NO_SHARE;
            float targetShare = isOut ? FULL_SHARE : NO_SHARE;
            float seconds = isOut ? settings.DrawSeconds : settings.SheathSeconds;
            OutShare = Mathf.MoveTowards(OutShare, targetShare, deltaTime / seconds);
        }
    }
}

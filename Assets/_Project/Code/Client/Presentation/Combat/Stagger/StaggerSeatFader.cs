using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Stagger
{
    /// <summary>Вес посадки ошеломлённого персонажа: плавно сажает на землю и поднимает. Саму позу ставит дорожка.</summary>
    /// <remarks>Корень, форма и симуляция от посадки не меняются.</remarks>
    public sealed class StaggerSeatFader
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_WEIGHT = 1f;
        private const float MIN_SECONDS = 0.01f;
        private const float HAND_SUPPORT_WEIGHT = 0.05f;

        private float _fadeShare;
        private float _actionWeight;
        private bool _isGrounded;

        /// <remarks>Новое действие забирает тело у посадки сразу, не дожидаясь подъёма.</remarks>
        public float Weight => math.smoothstep(NO_WEIGHT, FULL_WEIGHT, _fadeShare) * (FULL_WEIGHT - _actionWeight);

        /// <summary>Опираются ли руки на землю: оружие тогда убрано.</summary>
        public bool IsSupportingGround => _isGrounded && Weight > HAND_SUPPORT_WEIGHT;

        public void Advance(
            bool isStaggered,
            bool isGrounded,
            bool isDead,
            float actionWeight,
            float deltaTime,
            CharacterStaggerPoseSettings settings
        )
        {
            _isGrounded = isGrounded;
            _actionWeight = isStaggered ? NO_WEIGHT : math.saturate(actionWeight);

            if (isDead)
            {
                _fadeShare = NO_WEIGHT;

                return;
            }

            bool isSitting = isStaggered && isGrounded;
            float wantedShare = isSitting ? FULL_WEIGHT : NO_WEIGHT;
            float fadeSeconds = isSitting ? settings.SitDownSeconds : settings.StandUpSeconds;
            float frameSeconds = math.max(deltaTime, 0f);
            float fadeStep = frameSeconds / math.max(fadeSeconds, MIN_SECONDS);

            _fadeShare = Mathf.MoveTowards(_fadeShare, wantedShare, fadeStep);
        }

        public void Reset()
        {
            _fadeShare = NO_WEIGHT;
            _actionWeight = NO_WEIGHT;
            _isGrounded = false;
        }
    }
}

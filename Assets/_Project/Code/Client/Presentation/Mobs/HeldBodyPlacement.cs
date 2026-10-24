using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class HeldBodyPlacement
    {
        private const float NONE = 0f;
        private const float WHOLE = 1f;

        private Vector3 _lastShown;
        private bool _isOnHand;
        private Vector3 _releaseOffset;
        private float _releaseShare;

        public static Vector3 ScruffOf(Vector3 feet, Quaternion holderRotation, float bodyScale, CharacterCarriedPoseSettings settings)
        {
            return feet - holderRotation * HandToFeetOf(bodyScale, settings);
        }

        public static float ReachShareOf(in HeldBodyComponent held, uint actionStartTick, uint tick, float alpha)
        {
            float ticksSinceGrab = (int)(tick - held.GrabbedAtTick) + alpha;

            if (ticksSinceGrab < 0f)
            {
                int reachTicks = math.max(1, (int)(held.GrabbedAtTick - actionStartTick));

                return math.smoothstep(NONE, WHOLE, WHOLE + ticksSinceGrab / reachTicks);
            }

            return WHOLE - math.smoothstep(NONE, WHOLE, ticksSinceGrab / math.max(1, held.LiftTicks));
        }

        public void HangOnHand(Transform bodyRoot, Transform hand, Quaternion holderRotation, float bodyScale, CharacterCarriedPoseSettings settings)
        {
            Vector3 hanging = hand.position + holderRotation * HandToFeetOf(bodyScale, settings);

            bodyRoot.position = hanging;
            _lastShown = hanging;
            _isOnHand = true;
            _releaseShare = NONE;
        }

        public void LeaveHand(Transform bodyRoot, float deltaTime, CharacterCarriedPoseSettings settings)
        {
            if (_isOnHand)
            {
                _releaseOffset = _lastShown - bodyRoot.position;
                _releaseShare = WHOLE;
                _isOnHand = false;
            }

            if (_releaseShare <= NONE)
                return;

            bodyRoot.position += _releaseOffset * math.smoothstep(NONE, WHOLE, _releaseShare);
            _releaseShare = Mathf.MoveTowards(_releaseShare, NONE, deltaTime / settings.HandReleaseSeconds);
        }

        public void Reset()
        {
            _isOnHand = false;
            _releaseShare = NONE;
        }

        private static Vector3 HandToFeetOf(float bodyScale, CharacterCarriedPoseSettings settings)
        {
            return new Vector3(0f, -settings.HangPivotHeight, settings.HangAhead) * bodyScale;
        }
    }
}

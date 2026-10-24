using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class HeldBodyPlacement
    {
        private Vector3 _lastShown;
        private bool _isOnHand;
        private Vector3 _releaseOffset;
        private float _releaseShare;
        private readonly HeldBodyReach _heldBodyReach;

        public HeldBodyPlacement(HeldBodyReach heldBodyReachDependency)
        {
            _heldBodyReach = heldBodyReachDependency;
        }

        public void HangOnHand(Transform bodyRoot, Transform hand, Quaternion holderRotation, float bodyScale, CharacterCarriedPoseSettings settings)
        {
            Vector3 hanging = hand.position + holderRotation * _heldBodyReach.HandToFeetOf(bodyScale, settings);

            bodyRoot.position = hanging;
            _lastShown = hanging;
            _isOnHand = true;
            _releaseShare = HeldBodyReach.NONE;
        }

        public void LeaveHand(Transform bodyRoot, float deltaTime, CharacterCarriedPoseSettings settings)
        {
            if (_isOnHand)
            {
                _releaseOffset = _lastShown - bodyRoot.position;
                _releaseShare = HeldBodyReach.WHOLE;
                _isOnHand = false;
            }

            if (_releaseShare <= HeldBodyReach.NONE)
                return;

            bodyRoot.position += _releaseOffset * math.smoothstep(HeldBodyReach.NONE, HeldBodyReach.WHOLE, _releaseShare);
            _releaseShare = Mathf.MoveTowards(_releaseShare, HeldBodyReach.NONE, deltaTime / settings.HandReleaseSeconds);
        }

        public void Reset()
        {
            _isOnHand = false;
            _releaseShare = HeldBodyReach.NONE;
        }
    }
}

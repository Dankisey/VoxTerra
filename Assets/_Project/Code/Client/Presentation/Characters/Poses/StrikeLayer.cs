using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class StrikeLayer : IPoseLayer
    {
        private const float MIN_RELEASE_SECONDS = 0.01f;

        private readonly HumanoidPose _pose;
        private readonly PoseTrackLayer _track;

        private PoseTrackMoment _moment;

        public StrikeLayer(HumanoidPose pose)
        {
            _pose = pose;
            _track = new PoseTrackLayer(PoseLayerKind.Strike, pose.Feet);
        }

        public PoseLayerKind Kind => PoseLayerKind.Strike;

        public bool HasStrike { get; private set; }

        public float Weight { get; private set; }

        public bool PosesFreeHand => _track.IsPosed(PosePart.FreeHand);

        public float HeadPitch => _track.HeadLookPitch;

        public void SampleAt(in HumanoidActionInput action, uint tick, float alpha, bool isStaggered, float deltaTime, float releaseSeconds)
        {
            HasStrike = _pose.TryGetStrikeMoment(action, tick, alpha, out PoseTrackMoment moment, out float weight);

            if (HasStrike)
            {
                _moment = moment;
                Weight = weight;

                return;
            }

            float releaseStep = math.max(deltaTime, 0f) / math.max(releaseSeconds, MIN_RELEASE_SECONDS);
            Weight = isStaggered ? Mathf.MoveTowards(Weight, 0f, releaseStep) : 0f;
        }

        public void ChooseHand(in HumanoidActionInput action)
        {
            CreatureBone holdBone = CreatureBone.RightHand;
            Quaternion placement = Quaternion.identity;
            bool holdsWeapon = _pose.Equipment.IsBodyAction(action) == false
                && _pose.Equipment.IsHoldingWeapon
                && _pose.Equipment.TryGetHeldPiece(out holdBone, out placement);

            PoseTrackHands hands = holdsWeapon ? PoseTrackHands.HoldingBlade(holdBone, placement) : PoseTrackHands.EmptyLeading(holdBone);
            _track.ShowAt(_moment.Track, _moment.PhaseIndex, _moment.PhaseShare, Weight, hands);
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            return _track.TryGetTarget(bone, frame, out target);
        }
    }
}

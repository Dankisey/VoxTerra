using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Weapons;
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
        private readonly BonePlacement _bonePlacement;
        private readonly BowMotion _bowMotion;
        private readonly FootReach _footReach;
        private readonly PartTurn _partTurn;
        private readonly TorsoTurn _torsoTurn;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly PoseTrackSampler _poseTrackSampler;

        public StrikeLayer(HumanoidPose pose,
            BonePlacement bonePlacementDependency,
            BowMotion bowMotionDependency,
            FootReach footReachDependency,
            PartTurn partTurnDependency,
            TorsoTurn torsoTurnDependency,
            PairGroundProbe pairGroundProbeDependency,
            PoseTrackSampler poseTrackSamplerDependency
        )
        {
            _pairGroundProbe = pairGroundProbeDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _bonePlacement = bonePlacementDependency;
            _bowMotion = bowMotionDependency;
            _footReach = footReachDependency;
            _partTurn = partTurnDependency;
            _torsoTurn = torsoTurnDependency;
            _pose = pose;
            _track = new PoseTrackLayer(PoseLayerKind.Strike, pose.Feet,
                bonePlacementDependency: _bonePlacement,
                bowMotionDependency: _bowMotion,
                footReachDependency: _footReach,
                pairGroundProbeDependency: _pairGroundProbe,
                partTurnDependency: _partTurn,
                poseTrackSamplerDependency: _poseTrackSampler,
                torsoTurnDependency: _torsoTurn
            );
        }

        public PoseLayerKind Kind => PoseLayerKind.Strike;

        public bool HasStrike { get; private set; }

        public float Weight { get; private set; }

        public bool PosesFreeHand => _track.IsPosed(PosePart.FreeHand);

        public bool IsEmptyHanded { get; private set; }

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
            WeaponHold hold = new WeaponHold(CreatureBone.RightHand);
            bool holdsWeapon = _pose.Equipment.IsBodyAction(action) == false
                && _pose.Equipment.IsHoldingWeapon
                && _pose.Equipment.TryGetHeldPiece(out hold);

            IsEmptyHanded = holdsWeapon == false;
            PoseTrackHands hands = holdsWeapon ? new PoseTrackHands(PoseTrackGrip.Blade, hold) : new PoseTrackHands(PoseTrackGrip.EmptyHands, new WeaponHold(hold.Bone));
            _track.ShowAt(_moment.Track, _moment.PhaseIndex, _moment.PhaseShare, Weight, hands);
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            return _track.TryGetTarget(bone, frame, out target);
        }
    }
}

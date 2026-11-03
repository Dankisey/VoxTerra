using _Project.Code.Client.Presentation.Characters.Actions;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class SampledTrack
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_HEIGHT = 1f;
        private const float HEIGHT_TOLERANCE = 1e-4f;

        private readonly PosePartSample[] _samples;
        private readonly PartTurn _partTurn;
        private readonly PoseTrackSampler _poseTrackSampler;

        public SampledTrack(PartTurn partTurnDependency, PoseTrackSampler poseTrackSamplerDependency)
        {
            _partTurn = partTurnDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _samples = new PosePartSample[_poseTrackSampler.PartCount];
        }

        public float Weight { get; private set; }

        public bool IsShown => Weight > NO_WEIGHT;

        public PoseTrackHands Hands { get; private set; } = new PoseTrackHands(PoseTrackGrip.EmptyHands, new _Project.Code.Client.Presentation.Combat.Weapons.WeaponHold(_Project.Code.Shared.Characters.CreatureBone.RightHand));

        public PosePartSample Hips => Of(PosePart.Hips);

        public PosePartSample Torso => Of(PosePart.Torso);

        public PosePartSample Head => Of(PosePart.Head);

        public float HeightShare => Torso.IsPosed ? Torso.HeightShare : FULL_HEIGHT;

        public bool IsTorsoLowered => math.abs(HeightShare - FULL_HEIGHT) > HEIGHT_TOLERANCE;

        public bool IsHeadFollowingLook => Head.IsPosed && Head.Space == PoseSpace.Look;

        public bool IsHeadPlaced => Head.IsPosed && Head.Space != PoseSpace.Look;

        public Quaternion HipsTurn => _partTurn.Of(Hips, PartTurn.WHOLE);

        public Quaternion ChestTurn => HipsTurn * _partTurn.Of(Torso, TorsoTurn.CHEST_SHARE);

        public void Show(PoseTrackPhase phase, float phaseShare, float weight, in PoseTrackHands hands)
        {
            _poseTrackSampler.Sample(phase, phaseShare, _samples);
            Hands = hands;
            Weight = math.saturate(weight);
        }

        public void Hide()
        {
            Weight = NO_WEIGHT;
        }

        public PosePartSample Of(PosePart part)
        {
            return _samples[(int)part];
        }

        public BowSample BowShape()
        {
            return new BowSample(Of(PosePart.WeaponHand), Of(PosePart.FreeHand), Torso, Head);
        }
    }
}

using _Project.Code.Client.Presentation.Characters.Actions;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Дорожка на нынешней доле фазы: выборка частей тела, вес и то, что держат кисти.</summary>
    public sealed class SampledTrack
    {
        private const float NO_WEIGHT = 0f;
        private const float FULL_HEIGHT = 1f;
        private const float HEIGHT_TOLERANCE = 1e-4f;

        private readonly PosePartSample[] _samples = new PosePartSample[PoseTrackSampler.PartCount];

        public float Weight { get; private set; }

        public bool IsShown => Weight > NO_WEIGHT;

        public PoseTrackHands Hands { get; private set; } = PoseTrackHands.Empty;

        public PosePartSample Hips => Of(PosePart.Hips);

        public PosePartSample Torso => Of(PosePart.Torso);

        public PosePartSample Head => Of(PosePart.Head);

        public float HeightShare => Torso.IsPosed ? Torso.HeightShare : FULL_HEIGHT;

        public bool IsTorsoLowered => math.abs(HeightShare - FULL_HEIGHT) > HEIGHT_TOLERANCE;

        public bool IsHeadFollowingLook => Head.IsPosed && Head.Space == PoseSpace.Look;

        public bool IsHeadPlaced => Head.IsPosed && Head.Space != PoseSpace.Look;

        public Quaternion HipsTurn => PartTurn.Of(Hips, PartTurn.WHOLE);

        /// <summary>Поворот груди от тела: таз уносит корпус, наклон корпуса ложится сверху.</summary>
        public Quaternion ChestTurn => HipsTurn * PartTurn.Of(Torso, TorsoTurn.CHEST_SHARE);

        /// <param name="phaseShare">Доля фазы от нуля до единицы.</param>
        public void Show(PoseTrackPhase phase, float phaseShare, float weight, in PoseTrackHands hands)
        {
            PoseTrackSampler.Sample(phase, phaseShare, _samples);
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

        /// <summary>Лук в выборке: кисть с луком и его осью, тянущая кисть, корпус и голова.</summary>
        public BowSample BowShape()
        {
            return BowSample.Of(Of(PosePart.WeaponHand), Of(PosePart.FreeHand), Torso, Head);
        }
    }
}

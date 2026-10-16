using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Удар или телесная способность: играет дорожку действия по тикам его фаз.</summary>
    /// <remarks>
    /// Кости ставит общий слой дорожки; здесь — какая фаза и с каким весом, и какой кистью бить. Вторая стопа
    /// держит вес и остаётся у шагателя.
    /// </remarks>
    public sealed class StrikeLayer : IPoseLayer
    {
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

        /// <summary>Ведёт ли удар и вторую кисть: тогда она главнее хвата и ножен.</summary>
        public bool PosesFreeHand => _track.IsPosed(PosePart.FreeHand);

        /// <summary>Встречный наклон головы позы, радианы с весом.</summary>
        public float HeadPitch => _track.HeadLookPitch;

        public void SampleAt(in HumanoidActionInput action, uint tick, float alpha)
        {
            HasStrike = _pose.TryGetStrikeMoment(action, tick, alpha, out _moment, out float weight);
            Weight = HasStrike ? weight : 0f;
        }

        /// <summary>Какой кистью бить: состояние оружия известно только после его обновления в этом кадре.</summary>
        /// <remarks>
        /// У телесного действия ведущая кисть правая, чем бы персонаж ни был вооружён: иначе поза, нарисованная
        /// для правой, с луком в левой уезжала в чужую кисть.
        /// </remarks>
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

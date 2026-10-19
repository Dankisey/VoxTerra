using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Удар или телесная способность: играет дорожку действия по тикам его фаз.</summary>
    /// <remarks>
    /// Кости ставит общий слой дорожки; здесь — какая фаза и с каким весом, и какой кистью бить. Вторая стопа
    /// держит вес и остаётся у шагателя. Прерванный удар не обрывается: его последний кадр гаснет, пока тело
    /// садится в оглушение, — иначе поза в один кадр перескакивала бы в стойку.
    /// </remarks>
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

        /// <summary>Ведёт ли удар и вторую кисть: тогда она главнее хвата и ножен.</summary>
        public bool PosesFreeHand => _track.IsPosed(PosePart.FreeHand);

        /// <summary>Встречный наклон головы позы, радианы с весом.</summary>
        public float HeadPitch => _track.HeadLookPitch;

        /// <param name="releaseSeconds">За сколько гаснет прерванный оглушением удар.</param>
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

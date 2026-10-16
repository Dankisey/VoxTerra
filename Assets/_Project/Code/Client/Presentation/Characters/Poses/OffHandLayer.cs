using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Вторая кисть: на рукояти двуручного хвата или на точке покоя у ножен.</summary>
    /// <remarks>
    /// Пока вторую кисть ведёт дорожка удара, хват и ножны ей уступают: иначе жест двумя руками — с одной рукой
    /// у бедра. Хват читается с уже поставленного оружия, поэтому кисть с оружием сборщик ставит раньше.
    /// </remarks>
    public sealed class OffHandLayer : IPoseLayer
    {
        private readonly HumanoidPose _pose;
        private readonly StrikeLayer _strike;

        private OffHandHold _hold;

        public OffHandLayer(HumanoidPose pose, StrikeLayer strike)
        {
            _pose = pose;
            _strike = strike;
        }

        private enum OffHandHold
        {
            Strike = 0,
            Grip = 1,
            Rest = 2
        }

        public PoseLayerKind Kind => PoseLayerKind.OffHand;

        /// <remarks>Идёт после выбора ведущей кисти удара: свободна та, что не занята позой.</remarks>
        public void ChooseHold(in HumanoidActionInput action)
        {
            if (_strike.PosesFreeHand)
            {
                _hold = OffHandHold.Strike;

                return;
            }

            _hold = _pose.Equipment.IsTwoHandedGrip(action) ? OffHandHold.Grip : OffHandHold.Rest;
        }

        /// <remarks>Вторую кисть удара ставит слой удара: здесь для неё целей нет.</remarks>
        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            return _hold switch
            {
                OffHandHold.Grip => TryGetGripTarget(bone, frame, out target),

                OffHandHold.Rest => TryGetRestTarget(bone, frame, out target),

                _ => false
            };
        }

        private bool TryGetGripTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool hasGrip = _pose.Equipment.TryGetOffHandGrip(out WeaponGrip grip);

            if (hasGrip == false || grip.OffHandBone != bone)
                return false;

            target = BoneTarget.Place(grip.Position, grip.Rotation * frame.Rig.RestRotationOf(bone), BoneTarget.FULL_WEIGHT);

            return true;
        }

        /// <remarks>Точка в осях персонажа: тело едет и вертится, а кисть обязана оставаться на ножнах.</remarks>
        private bool TryGetRestTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool hasRest = _pose.Equipment.TryGetOffHandRest(out Vector3 local, out CreatureBone restBone);

            if (hasRest == false || restBone != bone)
                return false;

            target = BoneTarget.Move(frame.PosePoint(local), BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}

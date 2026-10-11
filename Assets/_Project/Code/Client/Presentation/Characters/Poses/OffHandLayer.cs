using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Вторая кисть: по дуге удара, на рукояти двуручного хвата или на точке покоя у ножен.</summary>
    /// <remarks>
    /// Пока поза ведёт вторую кисть, она главнее хвата и ножен: иначе жест двумя руками — с одной рукой у бедра.
    /// Хват читается с уже поставленного оружия, поэтому кисть с оружием сборщик ставит раньше.
    /// </remarks>
    public sealed class OffHandLayer : IHumanoidPoseLayer
    {
        private const float NO_PITCH = 0f;

        private readonly HumanoidPose _pose;
        private readonly StrikeLayer _strike;

        private OffHandHold _hold;
        private CreatureBone _strikeHand;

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

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.OffHand;

        /// <remarks>Идёт после выбора ведущей кисти удара: свободна та, что не занята позой.</remarks>
        public void ChooseHold(in HumanoidActionInput action)
        {
            bool drivesOffHand = _strike.HasStrike && _strike.Sample.UsesOffHand;

            if (drivesOffHand)
            {
                _hold = OffHandHold.Strike;
                _strikeHand = HumanoidPoseComposer.OppositeHandOf(_strike.PosedHand);

                return;
            }

            _hold = _pose.IsTwoHandedGrip(action) ? OffHandHold.Grip : OffHandHold.Rest;
        }

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            return _hold switch
            {
                OffHandHold.Strike => TryGetStrikeTarget(bone, frame, out target),

                OffHandHold.Grip => TryGetGripTarget(bone, frame, out target),

                _ => TryGetRestTarget(bone, frame, out target)
            };
        }

        private bool TryGetStrikeTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (bone != _strikeHand)
                return false;

            Vector3 point = frame.RigTransform.TransformPoint((Vector3)_strike.Sample.OffHand);
            Quaternion rotation = BonePlacement.TargetRotationOf(frame.Rig, bone, frame.BodyYaw, NO_PITCH);
            target = BoneTarget.Place(point, rotation, _strike.Weight);

            return true;
        }

        private bool TryGetGripTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool hasGrip = _pose.TryGetOffHandGrip(out WeaponGrip grip);

            if (hasGrip == false || grip.OffHandBone != bone)
                return false;

            target = BoneTarget.Place(grip.Position, grip.Rotation * frame.Rig.RestRotationOf(bone), BoneTarget.FULL_WEIGHT);

            return true;
        }

        /// <remarks>Точка в осях персонажа: тело едет и вертится, а кисть обязана оставаться на ножнах.</remarks>
        private bool TryGetRestTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            bool hasRest = _pose.TryGetOffHandRest(out Vector3 local, out CreatureBone restBone);

            if (hasRest == false || restBone != bone)
                return false;

            target = BoneTarget.Move(frame.RigTransform.TransformPoint(local), BoneTarget.FULL_WEIGHT);

            return true;
        }
    }
}

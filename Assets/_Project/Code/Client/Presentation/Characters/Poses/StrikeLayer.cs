using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Удар или телесная способность: корпус, ведущая кисть и стопа пинка по дуге позы.</summary>
    /// <remarks>
    /// Поворот кисти выводится из направления оружия и его постоянного доворота на кости — без доворота заданное
    /// направление клинка не получить. Вторая стопа держит вес и остаётся у шагателя.
    /// </remarks>
    public sealed class StrikeLayer : IHumanoidPoseLayer
    {
        private readonly HumanoidPose _pose;

        private StrikeSample _sample;
        private CreatureBone _holdBone = CreatureBone.RightHand;
        private Quaternion _placement = Quaternion.identity;
        private bool _holdsWeapon;

        public StrikeLayer(HumanoidPose pose)
        {
            _pose = pose;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.Strike;

        public bool HasStrike { get; private set; }

        public float Weight { get; private set; }

        public StrikeSample Sample => _sample;

        /// <summary>Кисть, которую ведёт удар; без удара — правая.</summary>
        public CreatureBone PosedHand => HasStrike ? _holdBone : CreatureBone.RightHand;

        /// <summary>Встречный наклон головы позы, радианы с весом.</summary>
        public float HeadPitch => HasStrike ? math.radians(_sample.HeadPitch) * Weight : 0f;

        public void SampleAt(in HumanoidActionInput action, uint tick, float alpha)
        {
            HasStrike = _pose.TryGetStrikeSample(action, tick, alpha, out _sample, out float weight);
            Weight = weight;
        }

        /// <summary>Какой кистью бить: состояние оружия известно только после его обновления в этом кадре.</summary>
        /// <remarks>
        /// У телесного действия ведущая кисть правая, чем бы персонаж ни был вооружён: иначе поза, нарисованная
        /// для правой, с луком в левой уезжала в чужую кисть.
        /// </remarks>
        public void ChooseHand(in HumanoidActionInput action)
        {
            _holdBone = CreatureBone.RightHand;
            _placement = Quaternion.identity;
            _holdsWeapon = _pose.IsBodyAction(action) == false
                && _pose.IsHoldingWeapon
                && _pose.TryGetHeldPiece(out _holdBone, out _placement);
        }

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (HasStrike == false)
                return false;

            if (TorsoTurn.TryGetShare(bone, out float share))
            {
                Quaternion turn = TorsoTurn.RotationOf(frame.Rig, bone, frame.BodyYaw, _sample.Lean, _sample.Twist, share);
                target = BoneTarget.Turn(turn, Weight);

                return true;
            }

            if (bone == _holdBone)
            {
                target = HandTarget(frame);

                return true;
            }

            return TryGetFootTarget(bone, frame, out target);
        }

        /// <remarks>Пустая кисть доворачивается по корпусу: послушная невидимому клинку, она проворачивалась вокруг себя.</remarks>
        private BoneTarget HandTarget(in HumanoidPoseFrame frame)
        {
            Transform rigTransform = frame.RigTransform;
            Vector3 position = rigTransform.TransformPoint((Vector3)_sample.Hand);
            Quaternion weapon = _holdsWeapon
                ? rigTransform.rotation * (Quaternion)StrikeMotion.WeaponRotation(_sample)
                : rigTransform.rotation;
            Quaternion rotation = weapon * Quaternion.Inverse(_placement) * frame.Rig.RestRotationOf(_holdBone);

            return BoneTarget.Place(position, rotation, Weight);
        }

        /// <remarks>
        /// Только длиной ноги: «стопа ниже таза» — правило ходьбы, а колено выше таза в пинке — нормальная фаза.
        /// Вместе с точкой приходит наклон стопы: без него пинок бьёт подъёмом, как по мячу.
        /// </remarks>
        private bool TryGetFootTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);
            CreatureBone drivenFoot = DrivenFootOf(_sample.FootSide);

            if (bone != drivenFoot)
                return false;

            FootPlacement feet = _pose.Feet;
            float3 driven = FootStepper.WithinJointReach(
                frame.RigTransform.TransformPoint((Vector3)_sample.Foot),
                feet.Hip,
                frame.Body.LegReach
            );
            float yaw = bone == CreatureBone.LeftFoot ? feet.LeftYaw : feet.RightYaw;
            Quaternion rotation = BonePlacement.TargetRotationOf(frame.Rig, bone, yaw, math.radians(_sample.FootPitchDegrees));
            target = BoneTarget.Place((Vector3)driven, rotation, Weight);

            return true;
        }

        private static CreatureBone DrivenFootOf(StrikeFootSide side)
        {
            return side switch
            {
                StrikeFootSide.Left => CreatureBone.LeftFoot,

                StrikeFootSide.Right => CreatureBone.RightFoot,

                _ => CreatureBone.None
            };
        }
    }
}

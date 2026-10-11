using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Натяжение лука: корпус и обе кисти; тянущая кисть держит хвост стрелы.</summary>
    /// <remarks>Лук ведёт обе кисти, и хват второй руки ему не нужен. Удар и натяжение исключают друг друга.</remarks>
    public sealed class BowLayer : IHumanoidPoseLayer
    {
        private readonly HumanoidPose _pose;

        private BowSample _sample;
        private CreatureBone _bowHand;
        private CreatureBone _stringHand;
        private Quaternion _placement = Quaternion.identity;
        private bool _hasHeldBow;
        private Vector3 _aimDirection;

        public BowLayer(HumanoidPose pose)
        {
            _pose = pose;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.Bow;

        public bool HasBow { get; private set; }

        public float Weight { get; private set; }

        /// <summary>Встречный наклон головы позы, радианы с весом.</summary>
        public float HeadPitch => HasBow ? math.radians(_sample.HeadPitch) * Weight : 0f;

        /// <param name="hasStrike">Идёт удар: натяжение не выбирается, а наклон лука сбрасывается.</param>
        public void SampleAt(in HumanoidPoseInput input, bool hasStrike, in CharacterProportions body, IWorld world)
        {
            HumanoidPoseClock clock = input.Clock;
            HasBow = false;
            Weight = 0f;

            if (hasStrike == false && _pose.TryGetBowSample(input.Action, clock.Tick, clock.Alpha, out _sample, out float weight))
            {
                float pitch = _pose.AdvanceBowPitch(world, input);
                HasBow = true;
                Weight = weight;
                _sample = BowMotion.WithAimPitch(_sample, pitch, body.Scale);

                return;
            }

            _pose.StopBowPitch();
        }

        /// <summary>Кисть с луком известна только после обновления оружия в этом кадре.</summary>
        public void ChooseHands(Transform rigTransform)
        {
            if (HasBow == false)
            {
                _hasHeldBow = false;

                return;
            }

            _hasHeldBow = _pose.TryGetHeldPiece(out _bowHand, out _placement);
            _stringHand = HumanoidPoseComposer.OppositeHandOf(_bowHand);
            _aimDirection = rigTransform.TransformDirection((Vector3)BowMotion.AimDirection(_sample));
        }

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (HasBow == false)
                return false;

            if (TorsoTurn.TryGetShare(bone, out float share))
            {
                float yaw = frame.BodyYaw + frame.StanceYaw;
                Quaternion turn = TorsoTurn.RotationOf(frame.Rig, bone, yaw, _sample.Lean, _sample.Twist, share);
                target = BoneTarget.Turn(turn, Weight);

                return true;
            }

            if (_hasHeldBow == false)
                return false;

            if (bone == _bowHand)
            {
                target = BowHandTarget(frame);

                return true;
            }

            if (bone == _stringHand)
            {
                target = StringHandTarget(frame);

                return true;
            }

            return false;
        }

        /// <summary>Фактическая точка тянущей кисти становится ноком тетивы и стрелы; без натяжения тетива прямая.</summary>
        /// <remarks>После сборки: тетива берёт кисть там, где она в итоге встала.</remarks>
        public void FitStringToHand(CreatureRigView rig)
        {
            if (HasBow == false)
            {
                _pose.ResetBowPose();

                return;
            }

            Transform stringHand = _hasHeldBow ? rig.BoneOf(_stringHand) : null;

            if (stringHand != null)
                _pose.ApplyBowPose(stringHand.position, _aimDirection);
        }

        private BoneTarget BowHandTarget(in HumanoidPoseFrame frame)
        {
            Transform rigTransform = frame.RigTransform;
            Vector3 position = rigTransform.TransformPoint((Vector3)_sample.BowHand);
            Quaternion weapon = rigTransform.rotation * (Quaternion)BowMotion.WeaponRotation(_sample);
            Quaternion rotation = weapon * Quaternion.Inverse(_placement) * frame.Rig.RestRotationOf(_bowHand);

            return BoneTarget.Place(position, rotation, Weight);
        }

        private BoneTarget StringHandTarget(in HumanoidPoseFrame frame)
        {
            Transform rigTransform = frame.RigTransform;
            Vector3 bowUp = rigTransform.TransformDirection((Vector3)_sample.BowUp);
            Vector3 nock = rigTransform.TransformPoint((Vector3)BowMotion.ArrowNock(_sample));
            Quaternion rotation = Quaternion.LookRotation(_aimDirection, bowUp) * frame.Rig.RestRotationOf(_stringHand);

            return BoneTarget.Place(nock, rotation, Weight);
        }
    }
}

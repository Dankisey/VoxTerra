using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Натяжение лука: корпус и обе кисти; вся поза повёрнута вокруг плеч точно на линию вылета.</summary>
    /// <remarks>
    /// Так кисти, лук, тетива и стрела совпадают с серверным вылетом и при крутом прицеле. Лук ведёт обе кисти,
    /// и хват второй руки ему не нужен. Удар и натяжение исключают друг друга.
    /// </remarks>
    public sealed class BowLayer : IHumanoidPoseLayer
    {
        private readonly HumanoidPose _pose;
        private readonly CharacterAnimationSettings _settings;

        private BowSample _sample;
        private CreatureBone _bowHand;
        private CreatureBone _stringHand;
        private Quaternion _placement = Quaternion.identity;
        private bool _hasHeldBow;
        private bool _hasAim;
        private float _yaw;
        private float _pitch;
        private Quaternion _aimRotation = Quaternion.identity;
        private Vector3 _aimDirection;

        public BowLayer(HumanoidPose pose, CharacterAnimationSettings settings)
        {
            _pose = pose;
            _settings = settings;
        }

        public HumanoidPoseLayerKind Kind => HumanoidPoseLayerKind.Bow;

        public bool HasBow { get; private set; }

        public float Weight { get; private set; }

        /// <summary>Встречный наклон головы позы, радианы с весом.</summary>
        public float HeadPitch => HasBow ? math.radians(_sample.HeadPitch) * Weight : 0f;

        /// <param name="hasStrike">Идёт удар: натяжение не выбирается, а направление лука забывается.</param>
        /// <param name="rigTransform">Видимое тело: стрела выходит из видимых ступней.</param>
        public void SampleAt(in HumanoidPoseInput input, bool hasStrike, Transform rigTransform, IWorld world)
        {
            HumanoidPoseClock clock = input.Clock;
            HasBow = false;
            Weight = 0f;

            float weight = 0f;
            bool hasSample = hasStrike == false
                && _pose.TryGetBowSample(input.Action, clock.Tick, clock.Alpha, out _sample, out weight);

            if (hasSample == false)
            {
                _hasAim = false;

                return;
            }

            HasBow = true;
            Weight = weight;

            // Доигрывая отпущенный выстрел после конца действия, лук держит последнее направление.
            if (input.Action.HasVisibleAction)
                FollowAim(input, rigTransform, world);
        }

        /// <summary>Курс, от которого голова отсчитывает поворот: с луком грудь смотрит в точку выстрела, а не по ходу тела.</summary>
        /// <remarks>При отходе корень тела смотрит прочь от цели: от него анатомический предел держал бы голову затылком к цели.</remarks>
        public float HeadBaseYawOf(float bodyYaw)
        {
            bool isAiming = HasBow && _hasAim;

            if (isAiming == false)
                return bodyYaw;

            return bodyYaw + FootStepper.WrappedAngle(_yaw - bodyYaw) * Weight;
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

            float yaw = _hasAim ? _yaw : MovementStep.YawOf(rigTransform.rotation);
            float pitch = _hasAim ? _pitch : 0f;
            _aimRotation = BowAim.AimRotationOf(_sample, yaw, pitch);
            _aimDirection = _aimRotation * (Vector3)BowMotion.AimDirection(_sample);
        }

        public bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target)
        {
            target = default(BoneTarget);

            if (HasBow == false)
                return false;

            if (TorsoTurn.TryGetShare(bone, out float share))
            {
                float aimYaw = _hasAim ? _yaw : frame.BodyYaw;
                Quaternion turn = TorsoTurn.RotationOf(frame.Rig, bone, aimYaw + frame.StanceYaw, _sample.Lean, _sample.Twist, share);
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

        /// <remarks>На выпуске сглаживание снимается: видимая стрела обязана уйти туда же, куда серверная.</remarks>
        private void FollowAim(in HumanoidPoseInput input, Transform rigTransform, IWorld world)
        {
            float3 lookDirection = LookDirection.Of(input.Look.x, input.Look.y);
            float3 direction = input.HasBowAim
                ? BowAim.LaunchDirectionOf(world, rigTransform.position, input.Shape.Height, input.BowAimPoint, lookDirection, input.BowProjectile)
                : lookDirection;
            float pitch = BowAim.PitchOf(direction);
            float yaw = BowAim.YawOf(direction);
            float deltaTime = input.Clock.DeltaTime;
            float timeConstant = _settings.Pose.BowPitchTimeConstant;
            bool isReleased = input.Action.VisiblePhase == CombatActionPhase.Release;
            bool isSmoothed = _hasAim && isReleased == false;

            _pitch = isSmoothed ? FootStepper.SmoothedScalar(_pitch, pitch, deltaTime, timeConstant) : pitch;
            _yaw = isSmoothed ? FootStepper.SmoothedAngleTowards(_yaw, yaw, deltaTime, timeConstant) : yaw;
            _hasAim = true;
        }

        /// <summary>Плечи — ось, вокруг которой вся поза доворачивается на линию вылета.</summary>
        private static Vector3 ShoulderOf(in HumanoidPoseFrame frame)
        {
            Transform rigTransform = frame.RigTransform;

            return rigTransform.position + rigTransform.rotation * new Vector3(0f, frame.Body.ShoulderHeight, 0f);
        }

        private Vector3 AimedPoint(in HumanoidPoseFrame frame, Vector3 authored)
        {
            Vector3 shoulder = ShoulderOf(frame);
            Quaternion aimTurn = _aimRotation * Quaternion.Inverse(frame.RigTransform.rotation);

            return shoulder + aimTurn * (frame.PosePoint(authored) - shoulder);
        }

        private BoneTarget BowHandTarget(in HumanoidPoseFrame frame)
        {
            Vector3 position = AimedPoint(frame, (Vector3)_sample.BowHand);
            Quaternion bow = _aimRotation * (Quaternion)BowMotion.WeaponRotation(_sample);
            Quaternion rotation = bow * Quaternion.Inverse(_placement) * frame.Rig.RestRotationOf(_bowHand);

            return BoneTarget.Place(position, rotation, Weight);
        }

        private BoneTarget StringHandTarget(in HumanoidPoseFrame frame)
        {
            Vector3 bowUp = _aimRotation * (Vector3)_sample.BowUp;
            Vector3 nock = AimedPoint(frame, (Vector3)BowMotion.ArrowNock(_sample));
            Quaternion rotation = Quaternion.LookRotation(_aimDirection, bowUp) * frame.Rig.RestRotationOf(_stringHand);

            return BoneTarget.Place(nock, rotation, Weight);
        }
    }
}

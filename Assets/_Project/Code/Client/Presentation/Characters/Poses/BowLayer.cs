using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class BowLayer : IPoseLayer
    {
        private const int STRING_RELEASE_TICKS = 1;

        private readonly HumanoidPose _pose;
        private readonly CharacterAnimationSettings _settings;
        private readonly PoseTrackLayer _track;

        private PoseTrackMoment _moment;
        private CreatureBone _stringHand = CreatureBone.LeftHand;
        private bool _hasHeldBow;
        private bool _hasAim;
        private float _yaw;
        private float _pitch;
        private Vector3 _aimDirection;
        private CombatActionPhase _stringPhase;
        private float _stringReleaseShare;
        private readonly BonePlacement _bonePlacement;
        private readonly BowAim _bowAim;
        private readonly BowMotion _bowMotion;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;
        private readonly HandBonePicker _handBonePicker;
        private readonly LookDirection _lookDirection;
        private readonly MovementStep _movementStep;
        private readonly PartTurn _partTurn;
        private readonly TorsoTurn _torsoTurn;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly PoseTrackSampler _poseTrackSampler;

        public BowLayer(HumanoidPose pose, CharacterAnimationSettings settings,
            BonePlacement bonePlacementDependency,
            BowAim bowAimDependency,
            BowMotion bowMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootReach footReachDependency,
            HandBonePicker handBonePickerDependency,
            LookDirection lookDirectionDependency,
            MovementStep movementStepDependency,
            PartTurn partTurnDependency,
            TorsoTurn torsoTurnDependency,
            PairGroundProbe pairGroundProbeDependency,
            PoseTrackSampler poseTrackSamplerDependency
        )
        {
            _pairGroundProbe = pairGroundProbeDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _bonePlacement = bonePlacementDependency;
            _bowAim = bowAimDependency;
            _bowMotion = bowMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footReach = footReachDependency;
            _handBonePicker = handBonePickerDependency;
            _lookDirection = lookDirectionDependency;
            _movementStep = movementStepDependency;
            _partTurn = partTurnDependency;
            _torsoTurn = torsoTurnDependency;
            _pose = pose;
            _settings = settings;
            _track = new PoseTrackLayer(PoseLayerKind.Bow, pose.Feet,
                bonePlacementDependency: _bonePlacement,
                bowMotionDependency: _bowMotion,
                footReachDependency: _footReach,
                pairGroundProbeDependency: _pairGroundProbe,
                partTurnDependency: _partTurn,
                poseTrackSamplerDependency: _poseTrackSampler,
                torsoTurnDependency: _torsoTurn
            );
        }

        public PoseLayerKind Kind => PoseLayerKind.Bow;

        public bool HasBow { get; private set; }

        public float Weight { get; private set; }

        public float HeadPitch => _track.HeadLookPitch;

        public CreatureBone StringHand => _stringHand;

        public bool HoldsBow => _hasHeldBow;

        public CombatActionPhase StringPhase => _stringPhase;

        public void SampleAt(in HumanoidPoseInput input, bool hasStrike, Transform rigTransform, IWorld world)
        {
            PoseClock clock = input.Clock;
            HasBow = false;
            Weight = 0f;
            _stringPhase = CombatActionPhase.Neutral;

            float weight = 0f;
            bool hasMoment = hasStrike == false
                && _pose.TryGetBowMoment(input.Action, clock.Tick, clock.Alpha, out _moment, out weight);

            if (hasMoment == false)
            {
                _hasAim = false;

                return;
            }

            HasBow = true;
            Weight = weight;

            if (input.Action.HasVisibleAction)
            {
                _stringPhase = (CombatActionPhase)input.Action.VisibleAction.PhaseIndex;
                _stringReleaseShare = math.saturate(_pose.BowPhaseElapsedTicks / STRING_RELEASE_TICKS);
            }

            if (input.Action.HasVisibleAction)
                FollowAim(input, rigTransform, world);
        }

        public float HeadBaseYawOf(float bodyYaw)
        {
            bool isAiming = HasBow && _hasAim;

            if (isAiming == false)
                return bodyYaw;

            return bodyYaw + _footMotionMath.WrappedAngle(_yaw - bodyYaw) * Weight;
        }

        public void ChooseHands(Transform rigTransform)
        {
            WeaponHold hold = new WeaponHold(CreatureBone.RightHand);
            _hasHeldBow = HasBow && _pose.Equipment.TryGetHeldPiece(out hold);
            _stringHand = _handBonePicker.OppositeHandOf(hold.Bone);

            PoseTrackHands hands = _hasHeldBow
                ? new PoseTrackHands(PoseTrackGrip.Bow, hold)
                : new PoseTrackHands(PoseTrackGrip.IgnoreHandRoleTargets, new WeaponHold(hold.Bone));
            _track.ShowAt(_moment.Track, _moment.PhaseIndex, _moment.PhaseShare, Weight, hands);

            if (HasBow == false)
                return;

            float yaw = _hasAim ? _yaw : _movementStep.YawOf(rigTransform.rotation);
            float pitch = _hasAim ? _pitch : 0f;
            BowSample shape = _track.BowShape();
            Quaternion aimRotation = _bowAim.AimRotationOf(shape, yaw, pitch);

            _aimDirection = aimRotation * (Vector3)_bowMotion.AimDirection(shape);
            _track.AimAt(new PoseTrackAim(aimRotation, yaw));
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            return _track.TryGetTarget(bone, frame, out target);
        }

        public void FitStringToHand(CreatureRigView rig)
        {
            bool isReleasing = HasBow && _hasHeldBow && _stringPhase == CombatActionPhase.Release;

            if (isReleasing)
            {
                _pose.Equipment.ReleaseBowString(_stringReleaseShare);

                return;
            }

            bool isDrawing = HasBow && _hasHeldBow
                && (_stringPhase == CombatActionPhase.Draw || _stringPhase == CombatActionPhase.Hold);
            Transform stringHand = isDrawing ? rig.BoneOf(_stringHand) : null;

            if (stringHand != null)
                _pose.Equipment.ApplyBowPose(StringPointOf(rig, stringHand), _aimDirection);
            else
                _pose.Equipment.ResetBowPose();
        }

        private Vector3 StringPointOf(CreatureRigView rig, Transform stringHand)
        {
            Vector3 hook = _settings.Body.HandShapes.StringHookPointOf(_stringHand);
            Vector3 localHook = Quaternion.Inverse(rig.RestRotationOf(_stringHand)) * hook;

            return stringHand.TransformPoint(localHook);
        }

        private void FollowAim(in HumanoidPoseInput input, Transform rigTransform, IWorld world)
        {
            float3 lookDirection = _lookDirection.Of(input.Look.x, input.Look.y);
            float3 direction = input.HasBowAim
                ? _bowAim.LaunchDirectionOf(world, rigTransform.position, input.Shape.Height, input.BowAimPoint, lookDirection, input.BowProjectile)
                : lookDirection;
            float pitch = _bowAim.PitchOf(direction);
            float yaw = _bowAim.YawOf(direction);
            float deltaTime = input.Clock.DeltaTime;
            float timeConstant = _settings.Pose.BowPitchTimeConstant;
            bool isReleased = input.Action.VisiblePhase == CombatActionPhase.Release;
            bool isSmoothed = _hasAim && isReleased == false;

            _pitch = isSmoothed ? _footMotionMath.SmoothedScalar(_pitch, pitch, deltaTime, timeConstant) : pitch;
            _yaw = isSmoothed ? _footMotionMath.SmoothedAngleTowards(_yaw, yaw, deltaTime, timeConstant) : yaw;
            _hasAim = true;
        }
    }
}

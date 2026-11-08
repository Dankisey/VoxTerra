using _Project.Code.Client.Presentation.Characters.Hands;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public sealed class HumanoidPoseDriver
    {
        private const float PROCEDURAL = BoneBlender.FULL_WEIGHT;

        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _settings;
        private readonly PoseComposer _composer;
        private readonly BoneBlender _boneBlender;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly MovementStep _movementStep;
        private readonly HandShapeChooser _handShapeChooser = new HandShapeChooser();

        public HumanoidPoseDriver(IWorld world, CharacterAnimationSettings settings,
            BoneBlender boneBlenderDependency,
            CharacterProportionCalculator characterProportionCalculatorDependency,
            MovementStep movementStepDependency
        )
        {
            _boneBlender = boneBlenderDependency;
            _characterProportionCalculator = characterProportionCalculatorDependency;
            _movementStep = movementStepDependency;
            _composer = new PoseComposer(boneBlenderDependency: _boneBlender);
            _world = world;
            _settings = settings;
        }

        public void Drive(HumanoidPose pose, in HumanoidPoseInput input)
        {
            pose.SmoothRig(input);

            CreatureRigView rig = pose.Rig;
            PoseClock clock = input.Clock;
            float deltaTime = clock.DeltaTime;

            if (input.IsDead)
            {
                pose.HeadStagger.Reset();
                pose.StaggerSeat.Reset();
                pose.ClimbPose.Reset();
                pose.SwimPose.Reset();
                pose.FallPose.Reset();
                pose.StepUp.Reset();
                pose.GlidePose.Reset();
                pose.CarriedPose.Reset();
                pose.Belly.Reset();
            }

            if (pose.HitReaction.IsHitStopped(clock.UnscaledTime))
                return;

            Transform rigTransform = rig.transform;

            CharacterProportions body = _characterProportionCalculator.Of(rig, rigTransform.lossyScale.y, _settings);
            StrikeLayer strike = pose.StrikeLayer;
            BowLayer bow = pose.BowLayer;

            bool isStaggeredAlive = input.IsStaggered && input.IsDead == false;
            strike.SampleAt(input.Action, clock.Tick, clock.Alpha, isStaggeredAlive, deltaTime, _settings.Body.StaggerPose.SitDownSeconds);
            bow.SampleAt(input, strike.HasStrike, rigTransform, _world);

            float actionWeight = input.Action.IsDodging ? PROCEDURAL : math.max(strike.Weight, bow.Weight);

            pose.StaggerSeat.Advance(input.IsStaggered, input.IsGrounded, input.IsDead, actionWeight, deltaTime, _settings.Body.StaggerPose);
            pose.ClimbPose.Advance(input.Climb, rigTransform.position, rigTransform.rotation, deltaTime, _settings.Body.ClimbPose);
            pose.SwimPose.Advance(
                input.IsSwimming,
                input.IsDead,
                actionWeight,
                rigTransform.position,
                rigTransform.rotation,
                IsHeadUnderWater(rig),
                deltaTime,
                _settings.Body.SwimPose
            );
            pose.GlidePose.Advance(input.Glide, input.IsDead, deltaTime, _settings.Body.GlidePose);
            pose.CarriedPose.Advance(input.IsHeld, input.IsThrown, input.IsDead, deltaTime, _settings.Body.CarriedPose);
            pose.RefreshWeapon(input.Action);
            pose.HandReachLayer.ReachFor(pose.FreeHand, input.FreeHandReach);

            float guardTargetDegrees = pose.Equipment.GuardStanceDegreesOf();
            float guardDegrees = pose.AdvanceGuardStance(guardTargetDegrees, deltaTime);
            bool isInStance = bow.HasBow || guardTargetDegrees != 0f;
            float stanceYaw = math.radians(_settings.Pose.AimStanceDegrees) * pose.AdvanceAimStance(bow.HasBow, deltaTime) + math.radians(guardDegrees);
            Quaternion stanceRotation = rigTransform.rotation * Quaternion.Euler(0f, math.degrees(stanceYaw), 0f);

            AdvanceStepUp(pose, input, rigTransform.position, body.Scale, deltaTime);
            float3 shownRoot = (float3)rigTransform.position - math.up() * pose.StepUp.Drop;
            pose.StepperLayer.Advance(input, shownRoot, stanceRotation, isInStance, body, _world, pose.StepUp);
            AdvanceFall(pose, input, actionWeight, deltaTime);
            pose.Tail.Advance(_settings.Body.Tail, rigTransform.rotation, pose.Feet, deltaTime,
                seatedWeight: pose.StaggerSeat.Weight, hasChainParts: pose.Rig.HasTailChainParts,
                glideWeight: pose.GlidePose.Weight);
            float bodyYaw = _movementStep.YawOf(rigTransform.rotation);
            float headBaseYaw = bow.HeadBaseYawOf(bodyYaw);
            pose.BodyMotionLayer.Advance(input, rigTransform, body, headBaseYaw - bodyYaw);
            strike.ChooseHand(input.Action);
            pose.OffHandLayer.ChooseHold(input.Action, deltaTime);
            bow.ChooseHands(rigTransform);
            ShowStaggerSeat(pose);
            AdvanceHandShapes(pose, input, deltaTime);
            pose.DamageLeanLayer.Advance(clock.UnscaledTime);

            if (input.IsDead == false)
                pose.HeadStagger.Advance(input.IsStaggered, deltaTime, _settings.Body.HeadStagger);

            AdvanceBelly(pose, body.Scale, deltaTime);

            float headPitchOffset = strike.HasStrike ? strike.HeadPitch : bow.HeadPitch;
            PoseFrame frame = new PoseFrame(input: input,
                rig: rig, body: body,
                stanceYaw: stanceYaw, headPitchOffset: headPitchOffset, headBaseYaw: headBaseYaw,
                world: _world,
                settings: _settings,
                dodgePoseShare: pose.Body.DodgePoseShare,
                movementStepDependency: _movementStep
            );

            _composer.Compose(pose.Layers, frame, pose.FirstHand);
            bow.FitStringToHand(rig);
            pose.Equipment.RefreshGliderWing(pose.GlidePose);
        }

        private void AdvanceStepUp(HumanoidPose pose, in HumanoidPoseInput input, float3 root, float scale, float deltaTime)
        {
            bool isClimbing = input.Climb.Mode != ClimbMode.None;
            bool isOnSupport = input.IsGrounded && isClimbing == false && input.IsSwimming == false;

            pose.StepUp.Advance(root, isOnSupport, scale, deltaTime, _settings.Body);
        }

        private void AdvanceFall(HumanoidPose pose, in HumanoidPoseInput input, float actionWeight, float deltaTime)
        {
            bool isClimbing = input.Climb.Mode != ClimbMode.None;
            bool isHeldUp = isClimbing || input.IsSwimming || input.Glide.IsOpen || input.IsHeld || input.IsThrown;
            bool isInFreeAir = input.IsAirborne && isHeldUp == false;
            float verticalSpeed = pose.Feet.BodyVelocity.y;

            pose.FallPose.Advance(isInFreeAir, input.IsDead, verticalSpeed, actionWeight, deltaTime, _settings.Body.FallPose);
        }

        private void ShowStaggerSeat(HumanoidPose pose)
        {
            bool holdsWeapon = pose.Equipment.TryGetPosedPieceOnHand(out WeaponHold hold);
            PoseTrackHands hands = new PoseTrackHands(holdsWeapon ? PoseTrackGrip.Blade : PoseTrackGrip.EmptyHands, hold);

            pose.StaggerSeatLayer.ShowAt(
                _settings.Body.StaggerPose.Seat,
                CharacterStaggerPoseSettings.SEAT_PHASE,
                CharacterStaggerPoseSettings.SEAT_PHASE_SHARE,
                pose.StaggerSeat.Weight,
                hands
            );
        }

        private void AdvanceHandShapes(HumanoidPose pose, in HumanoidPoseInput input, float deltaTime)
        {
            HandShape left = _handShapeChooser.ShapeOf(pose, input, CreatureBone.LeftHand);
            HandShape right = _handShapeChooser.ShapeOf(pose, input, CreatureBone.RightHand);
            pose.HandShapes.Advance(left, right, deltaTime, _settings.Body.HandShapes);
            pose.Claws.Advance(input.Action.HasVisibleAction, deltaTime, _settings.Body.Claws);
            pose.Rig.Hands.ResizeClaws(pose.Claws.SizeOf(_settings.Body.Claws));
        }

        private void AdvanceBelly(HumanoidPose pose, float scale, float deltaTime)
        {
            Transform hips = pose.Rig.BoneOf(CreatureBone.Hips);
            bool hasBelly = hips != null && pose.Rig.BoneOf(CreatureBone.Belly) != null;

            if (hasBelly)
                pose.Belly.Advance(hips.position.y, scale, deltaTime, _settings.Body.Belly);
        }

        private bool IsHeadUnderWater(CreatureRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            return head != null && _world.GetBlock((int3)math.floor((float3)head.position)) == BlockType.Water;
        }
    }
}

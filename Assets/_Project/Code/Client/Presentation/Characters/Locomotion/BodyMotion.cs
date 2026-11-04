using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class BodyMotion
    {
        private const float MIN_JUMP_ROLL_SHARE = 0.25f;

        private const float BOB_HALF_TURNS_PER_CYCLE = 4f;

        private const float HALF_TURNS_PER_WAVE = 2f;

        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const float ON = 1f;
        private const float OFF = 0f;
        private const float WHOLE = 1f;
        private const float HALF = 0.5f;

        private float3 _leftHand;
        private float3 _rightHand;

        // Smooth in body axes so sideways motion cannot drag hands through the torso.
        private float3 _leftLocalHand;
        private float3 _rightLocalHand;
        private float _leftHandPitch;
        private float _rightHandPitch;
        private float _bob;
        private float _roll;
        private float _twist;
        private float _previousSpeed;
        private float _previousVerticalSpeed;
        private float _lean;
        private float _crouch;
        private float _airShare;
        private float _stepUpShare;
        private float _stepUpLean;
        private float _stepUpDrop;
        private float _headYaw;
        private float _headPitch;
        private float _dodgePoseShare;
        private float2 _dodgeLocalDirection;
        private float _dodgeLeanRadians;
        private float _breathTime;
        private float _jumpRoll;
        private float _jumpRollSign = 1f;
        private float _jumpRollShare;
        private bool _isInitialized;
        private bool _wasAirborne;
        private bool _wasAirborneForRoll;
        private readonly ArmReachLimiter _armReachLimiter;
        private readonly DodgePose _dodgePose;
        private readonly FootMotionMath _footMotionMath;
        private readonly MovementStep _movementStep;

        public BodyMotion(
            ArmReachLimiter armReachLimiterDependency,
            DodgePose dodgePoseDependency,
            FootMotionMath footMotionMathDependency,
            MovementStep movementStepDependency
        )
        {
            _armReachLimiter = armReachLimiterDependency;
            _dodgePose = dodgePoseDependency;
            _footMotionMath = footMotionMathDependency;
            _movementStep = movementStepDependency;
        }

        public float3 LeftHand => _leftHand;
        public float3 RightHand => _rightHand;

        // Positive tips the fingers forward, showing the bend of the hidden elbow.
        public float LeftHandPitch => _leftHandPitch;

        public float RightHandPitch => _rightHandPitch;

        public float HipDrop { get; private set; }

        public float Lean => _lean + DodgeLean + _stepUpLean;

        public float Roll { get; private set; }

        public float Twist => _twist;

        public float HeadYaw => _headYaw;

        public float HeadPitch => _headPitch;

        public float DodgePoseShare => _dodgePoseShare;

        private float DodgeLean => _dodgeLocalDirection.y * _dodgePoseShare * _dodgeLeanRadians;
        private float DodgeRoll => -_dodgeLocalDirection.x * _dodgePoseShare * _dodgeLeanRadians;

        public void Update(
            float3 root,
            quaternion rotation,
            float2 look,
            bool isCombatMode,
            float3 velocity,
            float gaitPhase,
            float runShare,
            bool isAirborne,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings,
            bool isDodging = false,
            float dodgeYaw = 0f
        )
        {
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float moveShare = math.saturate(speed / math.max(settings.Arms.HandSwingFullSpeed, math.EPSILON));
            float bodyYaw = _movementStep.YawOf(rotation);

            UpdateLean(speed, moveShare * runShare, deltaTime, settings);
            UpdateCrouch(velocity.y, isAirborne, deltaTime, body.Scale, settings);
            UpdateAirShare(isAirborne, deltaTime, settings);
            UpdateJumpRoll(isAirborne, moveShare, deltaTime, settings);

            float breath = BreathOf(moveShare, deltaTime, settings);
            UpdateHead(bodyYaw, look, isCombatMode, deltaTime, settings);
            UpdateDodgePose(isDodging, bodyYaw, dodgeYaw, deltaTime, settings);
            UpdateSway(gaitPhase, moveShare, runShare, breath, body, deltaTime, settings);
            UpdateHands(root, rotation, gaitPhase, moveShare, runShare, breath, body, deltaTime, settings);
        }

        private void UpdateSway(
            float gaitPhase,
            float moveShare,
            float runShare,
            float breath,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings
        )
        {
            BodyAnimationSettings bodySettings = settings.Body;
            float walkingBob = BobAt(gaitPhase, WalkingBobPeakOf(settings)) * bodySettings.BobHeight;
            float runningBob = BobAt(gaitPhase, RunningBobPeakOf(settings)) * bodySettings.RunBobHeight;
            float bobTarget = math.lerp(walkingBob, runningBob, runShare) * moveShare * body.Scale;
            float rollTarget = math.sin(gaitPhase * HALF_TURNS_PER_WAVE * math.PI) * math.radians(bodySettings.RollDegrees) * moveShare;
            float twistDegrees = math.lerp(bodySettings.TwistDegrees, bodySettings.RunTwistDegrees, runShare);
            float twistTarget = LeftArmSwingAt(gaitPhase) * math.radians(twistDegrees) * moveShare;

            _bob = _footMotionMath.SmoothedScalar(_bob, bobTarget, deltaTime, bodySettings.SwayTimeConstant);
            _roll = _footMotionMath.SmoothedScalar(_roll, rollTarget, deltaTime, bodySettings.SwayTimeConstant);
            _twist = _footMotionMath.SmoothedScalar(_twist, twistTarget, deltaTime, bodySettings.SwayTimeConstant);

            HipDrop = _crouch - _bob - breath * settings.Body.BreathHeight * body.Scale + _stepUpDrop;
            Roll = _roll * (WHOLE - _airShare) + DodgeRoll + _jumpRoll;
        }

        private void UpdateHands(
            float3 root,
            quaternion rotation,
            float gaitPhase,
            float moveShare,
            float runShare,
            float breath,
            in CharacterProportions body,
            float deltaTime,
            CharacterAnimationSettings settings
        )
        {
            ArmAnimationSettings arms = settings.Arms;
            float leftSwing = LeftArmSwingAt(gaitPhase) * moveShare;
            float landShare = math.saturate(_crouch / math.max(settings.Body.MaxCrouch * body.Scale, math.EPSILON));
            float spread = math.radians(arms.AirArmSpreadDegrees) * _airShare
                + math.radians(arms.LandingArmSpreadDegrees) * landShare;
            float airSwing = math.radians(arms.AirArmSwingDegrees) * _airShare + math.radians(arms.StepUpArmSwingDegrees) * _stepUpShare;
            float3 dodgeTrail = new float3(-_dodgeLocalDirection.x, 0f, -_dodgeLocalDirection.y)
                * settings.Pose.DodgeHandTrail * _dodgePoseShare * body.Scale;
            quaternion torso = math.mul(quaternion.RotateY(_twist), math.mul(quaternion.RotateX(_lean), quaternion.RotateZ(_roll)));
            float lift = (arms.AirArmLiftShare * _airShare + settings.Body.BreathHandLiftShare * breath) * body.ArmReach;

            float3 leftOffset = HandOffsetOf(torso, LEFT, leftSwing, runShare, airSwing, spread, lift, body, settings);
            float3 rightOffset = HandOffsetOf(torso, RIGHT, -leftSwing, runShare, airSwing, spread, lift, body, settings);
            float3 leftTarget = WithDodgeTrail(leftOffset, dodgeTrail, LEFT, body);
            float3 rightTarget = WithDodgeTrail(rightOffset, dodgeTrail, RIGHT, body);

            float groundShare = WHOLE - _airShare;
            float leftPitch = HandPitchOf(leftSwing, runShare, arms) * groundShare;
            float rightPitch = HandPitchOf(-leftSwing, runShare, arms) * groundShare;

            if (_isInitialized == false)
            {
                _isInitialized = true;
                _leftLocalHand = leftTarget;
                _rightLocalHand = rightTarget;
                _leftHandPitch = leftPitch;
                _rightHandPitch = rightPitch;
            }
            else
            {
                _leftLocalHand = _footMotionMath.SmoothedTowards(_leftLocalHand, leftTarget, deltaTime, arms.HandTimeConstant);
                _rightLocalHand = _footMotionMath.SmoothedTowards(_rightLocalHand, rightTarget, deltaTime, arms.HandTimeConstant);
                _leftHandPitch = _footMotionMath.SmoothedScalar(_leftHandPitch, leftPitch, deltaTime, arms.HandTimeConstant);
                _rightHandPitch = _footMotionMath.SmoothedScalar(_rightHandPitch, rightPitch, deltaTime, arms.HandTimeConstant);
            }

            _leftHand = root + math.mul(rotation, _leftLocalHand);
            _rightHand = root + math.mul(rotation, _rightLocalHand);
        }

        // A walking elbow bends only on the forward swing; a running elbow stays bent and the forearm sweeps from down-back to ahead.
        private float HandPitchOf(float swing, float runShare, ArmAnimationSettings arms)
        {
            float walking = math.radians(arms.WalkHandForwardPitchDegrees) * math.max(swing, 0f);
            float forwardShare = swing * HALF + HALF;
            float running = math.radians(math.lerp(arms.RunHandBackPitchDegrees, arms.RunHandForwardPitchDegrees, forwardShare));

            return math.lerp(walking, running, runShare);
        }

        private float3 HandOffsetOf(
            quaternion torso,
            float sideSign,
            float swing,
            float runShare,
            float airSwing,
            float extraSpread,
            float lift,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            float3 hips = new float3(0f, body.HipHeight - HipDrop, 0f);
            float3 shoulderFromHips = new float3(sideSign * body.ShoulderHalfWidth, body.ShoulderHeight - body.HipHeight, 0f);
            float3 shoulder = hips + math.mul(torso, shoulderFromHips);

            float3 hanging = HangingArmOf(sideSign, swing, airSwing, extraSpread, body, settings);
            float3 running = RunningArmOf(sideSign, swing, airSwing, extraSpread, body, settings);
            float3 arm = _armReachLimiter.WithinArmReach(math.lerp(hanging, running, runShare) + new float3(0f, lift, 0f), body);
            float3 local = shoulder + math.mul(torso, arm);

            local.y -= settings.Arms.HandRestDrop * body.Scale * (WHOLE - runShare);
            local.x = OutsideTorso(local.x, sideSign, body);

            return local;
        }

        private float3 HangingArmOf(
            float sideSign,
            float swing,
            float airSwing,
            float extraSpread,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            float spread = SpreadOf(body) + extraSpread;
            // A positive swing brings the hand forward, as in the running arm; a turn about X moves a hanging arm backward.
            float angle = airSwing - swing * math.radians(settings.Arms.HandSwingDegrees);
            float3 arm = new float3(sideSign * math.sin(spread), -math.cos(spread), 0f) * body.ArmReach;
            float3 swung = math.mul(quaternion.RotateX(angle), arm);

            swung.y = arm.y + (swung.y - arm.y) * settings.Arms.HandArcRise;

            return swung;
        }

        private float3 RunningArmOf(
            float sideSign,
            float swing,
            float airSwing,
            float extraSpread,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            ArmAnimationSettings arms = settings.Arms;
            float reach = body.ArmReach;
            float sideways = arms.RunSwingSidewaysShare * reach;
            float outward = math.max(body.HandClearance - body.ShoulderHalfWidth, 0f) + sideways;
            float x = sideSign * (outward - sideways * swing + math.sin(extraSpread) * reach);
            float y = -arms.RunHandDropShare * reach + arms.RunSwingRiseShare * reach * swing;
            float z = arms.RunHandForwardShare * reach + arms.RunSwingLengthShare * reach * swing + math.sin(airSwing) * reach;

            return new float3(x, y, z);
        }

        private float LeftArmSwingAt(float gaitPhase)
        {
            return math.sin(gaitPhase * HALF_TURNS_PER_WAVE * math.PI + math.PI);
        }

        private float BobAt(float gaitPhase, float peakPhase)
        {
            return math.cos((gaitPhase - peakPhase) * BOB_HALF_TURNS_PER_CYCLE * math.PI);
        }

        // A walker is highest over the standing foot, halfway through the swing of the other foot.
        private float WalkingBobPeakOf(CharacterAnimationSettings settings)
        {
            return settings.Legs.SwingShare * HALF;
        }

        // A runner is highest halfway through the flight, when both feet are in the air.
        private float RunningBobPeakOf(CharacterAnimationSettings settings)
        {
            return (settings.Legs.RunSwingShare - HALF) * HALF;
        }

        private float3 WithDodgeTrail(float3 hand, float3 dodgeTrail, float sideSign, in CharacterProportions body)
        {
            hand += dodgeTrail;
            hand.x = OutsideTorso(hand.x, sideSign, body);

            return hand;
        }

        private float OutsideTorso(float x, float sideSign, in CharacterProportions body)
        {
            return sideSign * math.max(x * sideSign, body.HandClearance);
        }

        private float SpreadOf(in CharacterProportions body)
        {
            float reach = math.max(body.ArmReach, math.EPSILON);
            float outward = math.clamp((body.HandClearance - body.ShoulderHalfWidth) / reach, -1f, 1f);

            return math.asin(outward);
        }

        private void UpdateHead(float bodyYaw, float2 look, bool isCombatMode, float deltaTime, CharacterAnimationSettings settings)
        {
            float desiredYaw = 0f;
            float desiredPitch = 0f;

            if (isCombatMode)
            {
                float yawLimit = math.radians(settings.Body.MaxHeadYawDegrees);
                float pitchLimit = math.radians(settings.Body.MaxHeadPitchDegrees);

                desiredYaw = math.clamp(_footMotionMath.WrappedAngle(look.x - bodyYaw), -yawLimit, yawLimit);
                desiredPitch = math.clamp(look.y, -pitchLimit, pitchLimit);
            }

            _headYaw = _footMotionMath.SmoothedAngleTowards(_headYaw, desiredYaw, deltaTime, settings.Body.HeadTimeConstant);
            _headPitch = _footMotionMath.SmoothedAngleTowards(_headPitch, desiredPitch, deltaTime, settings.Body.HeadTimeConstant);
        }

        private void UpdateDodgePose(bool isDodging, float bodyYaw, float dodgeYaw, float deltaTime, CharacterAnimationSettings settings)
        {
            float targetShare = isDodging ? ON : OFF;
            _dodgeLeanRadians = math.radians(settings.Pose.DodgeLeanDegrees);
            _dodgePoseShare = SmoothedShare(_dodgePoseShare, targetShare, deltaTime, settings.Pose.DodgePoseTimeConstant);

            if (isDodging)
                _dodgeLocalDirection = _dodgePose.LocalDirection(bodyYaw, dodgeYaw);
        }

        private void UpdateLean(float speed, float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            if (deltaTime <= 0f)
                return;

            float acceleration = (speed - _previousSpeed) / deltaTime;
            _previousSpeed = speed;

            float limit = math.radians(settings.Body.MaxLeanDegrees);
            float steady = math.radians(settings.Body.RunLeanDegrees) * speedShare;
            float fromAcceleration = math.radians(acceleration * settings.Body.LeanDegreesPerAcceleration);
            float desired = math.clamp(steady + fromAcceleration, -limit, limit);

            _lean = _footMotionMath.SmoothedAngleTowards(_lean, desired, deltaTime, settings.Body.LeanTimeConstant);
        }

        public void UpdateStepUp(StepUpSmoothing stepUp, float deltaTime, CharacterAnimationSettings settings)
        {
            float target = stepUp.IsSteppingUp ? ON : OFF;
            _stepUpDrop = stepUp.Drop;
            _stepUpShare = SmoothedShare(_stepUpShare, target, deltaTime, settings.Body.StepUpPoseTimeConstant);
            _stepUpLean = math.radians(settings.Body.StepUpLeanDegrees) * _stepUpShare;
        }

        private void UpdateAirShare(bool isAirborne, float deltaTime, CharacterAnimationSettings settings)
        {
            float target = isAirborne ? ON : OFF;
            _airShare = SmoothedShare(_airShare, target, deltaTime, settings.Arms.AirArmTimeConstant);
        }

        private void UpdateJumpRoll(bool isAirborne, float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            bool hasTakenOff = isAirborne && _wasAirborneForRoll == false;

            if (hasTakenOff)
            {
                _jumpRollShare = speedShare >= MIN_JUMP_ROLL_SHARE ? speedShare : 0f;

                if (_jumpRollShare > 0f)
                    _jumpRollSign = -_jumpRollSign;
            }

            _wasAirborneForRoll = isAirborne;

            float target = isAirborne
                ? _jumpRollSign * math.radians(settings.Body.JumpRollDegrees) * _jumpRollShare
                : 0f;

            _jumpRoll = _footMotionMath.SmoothedScalar(_jumpRoll, target, deltaTime, settings.Body.JumpRollTimeConstant);
        }

        private float BreathOf(float speedShare, float deltaTime, CharacterAnimationSettings settings)
        {
            _breathTime += deltaTime;

            float period = math.max(settings.Body.BreathSeconds, math.EPSILON);
            float share = math.saturate(WHOLE - speedShare) * math.saturate(WHOLE - _airShare);

            return math.sin(_breathTime * HALF_TURNS_PER_WAVE * math.PI / period) * share;
        }

        private void UpdateCrouch(float verticalSpeed, bool isAirborne, float deltaTime, float scale, CharacterAnimationSettings settings)
        {
            if (isAirborne)
            {
                _previousVerticalSpeed = verticalSpeed;
                _wasAirborne = true;
                _crouch = Recovered(_crouch, deltaTime, scale, settings);

                return;
            }

            if (_wasAirborne)
            {
                _wasAirborne = false;

                float fallSpeed = math.max(-_previousVerticalSpeed, 0f);
                float landingCrouch = fallSpeed * settings.Body.LandingCrouchPerFallSpeed * scale;

                _crouch = math.min(landingCrouch, settings.Body.MaxCrouch * scale);

                return;
            }

            _crouch = Recovered(_crouch, deltaTime, scale, settings);
        }

        private float Recovered(float crouch, float deltaTime, float scale, CharacterAnimationSettings settings)
        {
            float step = deltaTime / math.max(settings.Body.CrouchRecoverySeconds, math.EPSILON) * settings.Body.MaxCrouch * scale;

            return math.max(crouch - step, 0f);
        }

        private float SmoothedShare(float current, float target, float deltaTime, float timeConstant)
        {
            float3 smoothed = _footMotionMath.SmoothedTowards(
                new float3(current, 0f, 0f),
                new float3(target, 0f, 0f),
                deltaTime,
                timeConstant
            );

            return math.saturate(smoothed.x);
        }
    }
}

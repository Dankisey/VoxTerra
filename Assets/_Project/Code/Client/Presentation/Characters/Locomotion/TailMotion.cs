using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class TailMotion
    {
        private const float FULL_TURN = 2f * math.PI;
        private const float NO_TIME = 0f;
        private const float NO_TURN = 0f;
        private const float FULL_SHARE = 1f;
        private const float MIN_SECONDS = 0.01f;

        private float _liftDegrees;
        private float _seatedLiftDegrees;
        private float _swingDegrees;
        private float _swayCycle;
        private float _previousYaw;
        private bool _hasPreviousYaw;
        private readonly FootMotionMath _footMotionMath;
        private readonly MovementStep _movementStep;

        public TailMotion(FootMotionMath footMotionMathDependency, MovementStep movementStepDependency)
        {
            _footMotionMath = footMotionMathDependency;
            _movementStep = movementStepDependency;
        }

        public Quaternion TurnInBodyAxes
        {
            get
            {
                Quaternion lift = Quaternion.AngleAxis(_liftDegrees + _seatedLiftDegrees, Vector3.right);
                Quaternion swing = Quaternion.AngleAxis(_swingDegrees, Vector3.up);

                return swing * lift;
            }
        }

        public void Advance(TailAnimationSettings settings, Quaternion bodyRotation, FootPlacement feet, float deltaTime, float seatedWeight = 0f)
        {
            _seatedLiftDegrees = settings.SeatedLiftDegrees * math.saturate(seatedWeight);
            float yaw = _movementStep.YawOf(bodyRotation);
            float turnRate = TurnRateOf(yaw, deltaTime);
            float3 velocity = feet.BodyVelocity;
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float runShare = math.saturate(speed / settings.FullLiftSpeed);
            float strideBob = settings.StrideBobDegrees * runShare * math.sin(FULL_TURN * feet.GaitPhase);
            float wantedLift = settings.RunLiftDegrees * runShare + strideBob;
            float turnShare = math.clamp(math.degrees(turnRate) / settings.FullSwingTurnSpeed, -FULL_SHARE, FULL_SHARE);

            _swayCycle = math.frac(_swayCycle + math.max(deltaTime, NO_TIME) / math.max(settings.IdleSwaySeconds, MIN_SECONDS));

            float idleSway = settings.IdleSwayDegrees * (FULL_SHARE - runShare) * math.sin(FULL_TURN * _swayCycle);

            // Negate yaw so the rear-facing tail lags behind a turn.
            float wantedSwing = -settings.TurnSwingDegrees * turnShare + idleSway;

            _liftDegrees = _footMotionMath.SmoothedScalar(_liftDegrees, wantedLift, deltaTime, settings.TimeConstant);
            _swingDegrees = _footMotionMath.SmoothedScalar(_swingDegrees, wantedSwing, deltaTime, settings.TimeConstant);
        }

        private float TurnRateOf(float yaw, float deltaTime)
        {
            bool canMeasure = _hasPreviousYaw && deltaTime > NO_TIME;
            float turnRate = canMeasure ? _footMotionMath.WrappedAngle(yaw - _previousYaw) / deltaTime : NO_TURN;

            _previousYaw = yaw;
            _hasPreviousYaw = true;

            return turnRate;
        }
    }
}

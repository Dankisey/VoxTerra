using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    [CreateAssetMenu(fileName = "ArmAnimationSettings", menuName = "VoxTerra/Characters/Animation/Arm Animation")]
    public sealed class ArmAnimationSettings : ScriptableObject
    {
        internal const string HAND_CLEARANCE_FIELD = nameof(_handClearance);
        internal const string HAND_SWING_DEGREES_FIELD = nameof(_handSwingDegrees);

        [Tooltip("How far a hand may leave its shoulder, as a share of arm length. Above that only the excess is trimmed.")]
        [SerializeField, Range(0.5f, 1.2f)] private float _armReachShare = 0.85f;

        [Tooltip("How far a hand is held out from the body sideways, in meters. Keeps hands out of the torso.")]
        [SerializeField, Min(0.05f)] private float _handClearance = 0.4148f;

        [Tooltip("How far below the shoulder a hand hangs while standing still, in meters.")]
        [SerializeField, Min(0f)] private float _handRestDrop = 0.12f;

        [Tooltip("How far the hanging arm swings back and forth around the shoulder, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _handSwingDegrees = 48f;

        [Tooltip("How much the swinging hand rises at the ends of its arc, as a share of the swing.")]
        [SerializeField, Range(0f, 1f)] private float _handArcRise = 0.45f;

        [Tooltip("Speed in meters per second at which the arm swing and body sway reach full size. Running uses the same size, with its own arm shape.")]
        [SerializeField, Min(0.5f)] private float _handSwingFullSpeed = 6f;

        [Tooltip("How quickly a hand follows its target point, in seconds. Smaller follows faster.")]
        [SerializeField, Min(0.005f)] private float _handTimeConstant = 0.02f;

        [Tooltip("How far below the shoulder the running hand rides, as a share of arm length. Lower than the hanging pose on purpose: that is the bent elbow.")]
        [SerializeField, Range(0.1f, 1f)] private float _runHandDropShare = 0.66f;

        [Tooltip("How far ahead of the shoulder the running hand rides, as a share of arm length.")]
        [SerializeField, Range(0f, 1f)] private float _runHandForwardShare = 0.14f;

        [Tooltip("Forward and back travel of the running hand, as a share of arm length.")]
        [SerializeField, Range(0f, 1.5f)] private float _runSwingLengthShare = 0.32f;

        [Tooltip("Vertical travel of the running hand, as a share of arm length. Small: a pendulum arm reads as walking with straight arms.")]
        [SerializeField, Range(0f, 0.6f)] private float _runSwingRiseShare = 0.12f;

        [Tooltip("How far the running hand is drawn toward the middle of the body on the forward reach, as a share of arm length.")]
        [SerializeField, Range(0f, 0.8f)] private float _runSwingSidewaysShare = 0.18f;

        [Tooltip("How far a walking hand tips its fingers forward at the front of the swing, as the hidden elbow bends, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _walkHandForwardPitchDegrees = 25f;

        [Tooltip("How far a running fist tips forward behind the body, where the hidden forearm points down, in degrees.")]
        [SerializeField, Range(0f, 120f)] private float _runHandBackPitchDegrees = 40f;

        [Tooltip("How far a running fist tips forward at the front of the swing, where the hidden forearm points ahead, in degrees.")]
        [SerializeField, Range(0f, 120f)] private float _runHandForwardPitchDegrees = 95f;

        [Tooltip("How far the arms swing back while airborne, in degrees. Negative swings them forward.")]
        [SerializeField, Range(-60f, 60f)] private float _airArmSwingDegrees = -18f;

        [Tooltip("How far the arms spread out to the sides while airborne, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _airArmSpreadDegrees = 16f;

        [Tooltip("How far the arms spread out on landing, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _landingArmSpreadDegrees = 20f;

        [Tooltip("How far the hands rise while airborne, as a share of arm length.")]
        [SerializeField, Range(0f, 1f)] private float _airArmLiftShare = 0.26f;

        [Tooltip("How quickly the airborne arm pose blends in and out, in seconds.")]
        [SerializeField, Min(0.01f)] private float _airArmTimeConstant = 0.1f;

        [Tooltip("How far both arms swing forward while the body hops up onto a step, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _stepUpArmSwingDegrees;

        public float ArmReachShare => _armReachShare;

        public float HandClearance => _handClearance;

        public float HandRestDrop => _handRestDrop;

        public float HandSwingDegrees => _handSwingDegrees;

        public float HandArcRise => _handArcRise;

        public float HandSwingFullSpeed => _handSwingFullSpeed;
        public float HandTimeConstant => _handTimeConstant;

        public float RunHandDropShare => _runHandDropShare;

        public float RunHandForwardShare => _runHandForwardShare;

        public float RunSwingLengthShare => _runSwingLengthShare;

        public float RunSwingRiseShare => _runSwingRiseShare;

        public float RunSwingSidewaysShare => _runSwingSidewaysShare;

        public float WalkHandForwardPitchDegrees => _walkHandForwardPitchDegrees;

        public float RunHandBackPitchDegrees => _runHandBackPitchDegrees;

        public float RunHandForwardPitchDegrees => _runHandForwardPitchDegrees;

        public float AirArmSwingDegrees => _airArmSwingDegrees;

        public float AirArmSpreadDegrees => _airArmSpreadDegrees;

        public float LandingArmSpreadDegrees => _landingArmSpreadDegrees;

        public float AirArmLiftShare => _airArmLiftShare;

        public float AirArmTimeConstant => _airArmTimeConstant;

        public float StepUpArmSwingDegrees => _stepUpArmSwingDegrees;
    }
}

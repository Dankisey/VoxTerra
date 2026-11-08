using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Hands;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Combat.Stagger;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    [CreateAssetMenu(fileName = "BodyAnimationSettings", menuName = "VoxTerra/Characters/Animation/Body Animation")]
    public sealed class BodyAnimationSettings : ScriptableObject
    {
        internal const string BOB_HEIGHT_FIELD = nameof(_bobHeight);
        internal const string ROLL_DEGREES_FIELD = nameof(_rollDegrees);
        internal const string RUN_LEAN_DEGREES_FIELD = nameof(_runLeanDegrees);
        internal const string STAGGER_POSE_FIELD = nameof(_staggerPose);

        [Tooltip("Length of one full breath cycle while standing still, in seconds.")]
        [SerializeField, Min(0.5f)] private float _breathSeconds = 4f;

        [Tooltip("How far the body rises and falls with the breath, in meters.")]
        [SerializeField, Min(0f)] private float _breathHeight = 0.014f;

        [Tooltip("How much the hands follow the breath, as a share of the body movement.")]
        [SerializeField, Range(0f, 0.3f)] private float _breathHandLiftShare = 0.05f;

        [Tooltip("How far the body banks sideways on a running jump, in degrees. A jump from standing does not bank at all.")]
        [SerializeField, Range(0f, 30f)] private float _jumpRollDegrees = 4f;

        [Tooltip("How quickly the jump bank blends in and out, in seconds.")]
        [SerializeField, Min(0.01f)] private float _jumpRollTimeConstant = 0.22f;

        [Tooltip("How far the body bobs up and down over a walking step cycle, in meters. Highest over the standing foot.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.0593f;

        [Tooltip("How far the body bounces up and down over a running step cycle, in meters. Highest while both feet are in the air.")]
        [SerializeField, Min(0f)] private float _runBobHeight = 0.1f;

        [Tooltip("How far the torso turns toward the arm swinging forward, in degrees, while walking. The torso is one solid part, so the shoulders cannot turn against the hips.")]
        [SerializeField, Range(0f, 20f)] private float _twistDegrees = 5f;

        [Tooltip("How far the torso turns toward the arm swinging forward while running, in degrees.")]
        [SerializeField, Range(0f, 20f)] private float _runTwistDegrees = 8f;

        [Tooltip("Creatures have no run intent; they use the running gait above this speed, in meters per second.")]
        [SerializeField, Min(0f)] private float _runSpeedWithoutIntent = 3f;

        [Tooltip("How far the body rocks side to side over a step cycle, in degrees.")]
        [SerializeField, Range(0f, 20f)] private float _rollDegrees = 5f;

        [Tooltip("How quickly the body sway follows the gait phase, in seconds.")]
        [SerializeField, Min(0.01f)] private float _swayTimeConstant = 0.09f;

        [Tooltip("How far the body leans forward while running, in degrees. Walking stays upright.")]
        [SerializeField, Range(0f, 30f)] private float _runLeanDegrees = 6f;

        [Tooltip("Extra lean per unit of acceleration, in degrees. Leans into a start and away from a stop.")]
        [SerializeField, Min(0f)] private float _leanDegreesPerAcceleration = 0.5f;

        [Tooltip("Total lean the body may reach, in degrees, however it was accumulated.")]
        [SerializeField, Range(0f, 40f)] private float _maxLeanDegrees = 22f;

        [Tooltip("How quickly the lean follows its target, in seconds.")]
        [SerializeField, Min(0.01f)] private float _leanTimeConstant = 0.1f;

        [Tooltip("How far the head may turn away from the body, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _maxHeadYawDegrees = 70f;

        [Tooltip("How far the head may tilt up or down, in degrees.")]
        [SerializeField, Range(0f, 80f)] private float _maxHeadPitchDegrees = 45f;

        [Tooltip("Forward lean while the body hops up onto a step, in degrees: the push that carries it over the edge. Zero keeps the body upright.")]
        [SerializeField, Range(0f, 40f)] private float _stepUpLeanDegrees;

        [Tooltip("How quickly the step-up lean and arms blend in and out, in seconds.")]
        [SerializeField, Min(0.01f)] private float _stepUpPoseTimeConstant = 0.05f;

        [Tooltip("How quickly the shown body catches up with a step the simulation climbs in one tick, in seconds. About three of these to arrive.")]
        [SerializeField, Min(0.005f)] private float _stepUpCatchUpTimeConstant = 0.04f;

        [Tooltip("Highest rise on support shown as a step, in meters at normal height. A larger jump on support is a teleport and is not smoothed.")]
        [SerializeField, Min(0.1f)] private float _maxStepUpRise = 2.1f;

        [Tooltip("How quickly the head follows the look direction, in seconds.")]
        [SerializeField, Min(0.01f)] private float _headTimeConstant = 0.12f;

        [Tooltip("Head sway while the character or creature is staggered.")]
        [SerializeField] private StaggerHeadSettings _headStagger = new StaggerHeadSettings();

        [Tooltip("Grounded character stagger pose: sitting with both hands supporting the body behind it.")]
        [SerializeField] private CharacterStaggerPoseSettings _staggerPose = new CharacterStaggerPoseSettings();

        [Tooltip("Player pose on a wall: body against it, hands and feet regripping along the climbed path, hands on the edge while pulling up.")]
        [SerializeField] private CharacterClimbPoseSettings _climbPose = new CharacterClimbPoseSettings();

        [Tooltip("Player pose in water: body along its motion, arm strokes and kicks; upright paddling in place.")]
        [SerializeField] private CharacterSwimPoseSettings _swimPose = new CharacterSwimPoseSettings();

        [Tooltip("Pose in the air: arms reach up and out from the takeoff on, the whole fall keeps it with a sway.")]
        [SerializeField] private CharacterFallPoseSettings _fallPose = new CharacterFallPoseSettings();

        [Tooltip("Player pose on the glider: hanging face down under the wing, hands on the bar, legs trailing; and the wing itself.")]
        [SerializeField] private CharacterGlidePoseSettings _glidePose = new CharacterGlidePoseSettings();

        [Tooltip("Hanging in somebody's hand and tumbling through the air after a throw.")]
        [SerializeField] private CharacterCarriedPoseSettings _carriedPose = new CharacterCarriedPoseSettings();

        [Tooltip("Belly bounce of a creature with a belly bone. Bodies without one ignore it.")]
        [SerializeField] private BellyAnimationSettings _belly = new BellyAnimationSettings();

        [Tooltip("Tail motion of a body with a tail bone. Bodies without one ignore it.")]
        [SerializeField] private TailAnimationSettings _tail = new TailAnimationSettings();

        [Tooltip("Finger shapes of the hands and how fast a hand changes between them.")]
        [SerializeField] private HandShapeSettings _handShapes = new HandShapeSettings();

        [Tooltip("Claws of hands that have claw pieces: their rest size and how they come out with an action. Hands without claws ignore it.")]
        [SerializeField] private ClawSettings _claws = new ClawSettings();

        [Tooltip("How far the hips may drop below the rest pose, in meters.")]
        [SerializeField, Min(0f)] private float _maxCrouch = 0.1422f;

        [Tooltip("Crouch depth gained per unit of landing speed, in meters.")]
        [SerializeField, Min(0f)] private float _landingCrouchPerFallSpeed = 0.0166f;

        [Tooltip("How long the character takes to stand back up after a landing crouch, in seconds.")]
        [SerializeField, Min(0.01f)] private float _crouchRecoverySeconds = 0.28f;

        public float BreathSeconds => _breathSeconds;

        public float BreathHeight => _breathHeight;

        public float BreathHandLiftShare => _breathHandLiftShare;

        public float JumpRollDegrees => _jumpRollDegrees;

        public float JumpRollTimeConstant => _jumpRollTimeConstant;
        public float BobHeight => _bobHeight;
        public float RunBobHeight => _runBobHeight;
        public float TwistDegrees => _twistDegrees;
        public float RunTwistDegrees => _runTwistDegrees;
        public float RunSpeedWithoutIntent => _runSpeedWithoutIntent;
        public float RollDegrees => _rollDegrees;

        public float SwayTimeConstant => _swayTimeConstant;

        public float RunLeanDegrees => _runLeanDegrees;

        public float LeanDegreesPerAcceleration => _leanDegreesPerAcceleration;
        public float MaxLeanDegrees => _maxLeanDegrees;
        public float LeanTimeConstant => _leanTimeConstant;

        public float MaxHeadYawDegrees => _maxHeadYawDegrees;

        public float MaxHeadPitchDegrees => _maxHeadPitchDegrees;

        public float StepUpLeanDegrees => _stepUpLeanDegrees;

        public float StepUpPoseTimeConstant => _stepUpPoseTimeConstant;
        public float StepUpCatchUpTimeConstant => _stepUpCatchUpTimeConstant;
        public float MaxStepUpRise => _maxStepUpRise;
        public float HeadTimeConstant => _headTimeConstant;
        public StaggerHeadSettings HeadStagger => _headStagger;
        public CharacterStaggerPoseSettings StaggerPose => _staggerPose;
        public CharacterClimbPoseSettings ClimbPose => _climbPose;
        public CharacterSwimPoseSettings SwimPose => _swimPose;
        public CharacterFallPoseSettings FallPose => _fallPose;
        public CharacterGlidePoseSettings GlidePose => _glidePose;
        public CharacterCarriedPoseSettings CarriedPose => _carriedPose;
        public BellyAnimationSettings Belly => _belly;
        public TailAnimationSettings Tail => _tail;
        public HandShapeSettings HandShapes => _handShapes;
        public ClawSettings Claws => _claws;

        public float MaxCrouch => _maxCrouch;

        public float LandingCrouchPerFallSpeed => _landingCrouchPerFallSpeed;
        public float CrouchRecoverySeconds => _crouchRecoverySeconds;
    }
}

using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    [CreateAssetMenu(fileName = "LegAnimationSettings", menuName = "VoxTerra/Characters/Animation/Leg Animation")]
    public sealed class LegAnimationSettings : ScriptableObject
    {
        internal const string STANCE_HALF_WIDTH_FIELD = nameof(_stanceHalfWidth);
        internal const string MIN_FOOT_SEPARATION_FIELD = nameof(_minFootSeparation);
        internal const string MAX_FOOT_SIDEWAYS_FIELD = nameof(_maxFootSideways);
        internal const string LEG_REACH_SHARE_FIELD = nameof(_legReachShare);
        internal const string MAX_STEPS_PER_SECOND_FIELD = nameof(_maxStepsPerSecond);
        internal const string MIN_STEPS_PER_SECOND_FIELD = nameof(_minStepsPerSecond);
        internal const string SWING_SHARE_FIELD = nameof(_swingShare);
        internal const string MAX_SWING_TICKS_FIELD = nameof(_maxSwingTicks);
        internal const string MIN_SWING_TICKS_FIELD = nameof(_minSwingTicks);
        internal const string SWING_ARC_HEIGHT_FIELD = nameof(_swingArcHeight);

        [Tooltip("Half the distance between the feet when standing still, in meters.")]
        [SerializeField, Min(0.05f)] private float _stanceHalfWidth = 0.237f;

        [Tooltip("Closest the two feet may ever come to each other, in meters. Keeps them from crossing.")]
        [SerializeField, Min(0.01f)] private float _minFootSeparation = 0.4504f;

        [Tooltip("How far a foot may stand out to the side of the hip, in meters.")]
        [SerializeField, Min(0.1f)] private float _maxFootSideways = 0.7704f;

        [Tooltip("How far a foot may leave its hip, as a share of hip height. Past the straight leg the step stops growing.")]
        [SerializeField, Range(0.5f, 2.5f)] private float _legReachShare = 1.85f;

        [Tooltip("How far below the hip the ankle always stays, as a share of hip height.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _footClearanceShare = 0.35f;

        [Tooltip("Upper limit on step frequency. Speed never reaches it; fast turns do, when the body spins after the camera.")]
        [SerializeField, Range(2f, 20f)] private float _maxStepsPerSecond = 12f;

        [Tooltip("How much of the allowed leg reach a normal step actually uses. Below one leaves room for uneven ground.")]
        [SerializeField, Range(0.3f, 1f)] private float _stepReachUseShare = 0.8f;

        [Tooltip("Walking step length = this × hip height × Froude number ^ exponent, where the Froude number is speed² / (gravity × hip height). Measured people walk at about 1.15, but the game walk is far faster than a real one, so a longer step keeps it from mincing. Zero steps at the full usable reach at every speed.")]
        [SerializeField, Min(0f)] private float _relativeStepLength;

        [Tooltip("Running step length, by the same formula as walking. About 1.15 for people.")]
        [SerializeField, Min(0f)] private float _runRelativeStepLength;

        [Tooltip("Exponent of the Froude number in the measured step length; about 0.3 for people.")]
        [SerializeField, Range(0f, 1f)] private float _stepLengthSpeedExponent = 0.3f;

        [Tooltip("Lower limit on step frequency, so a crawl still reads as walking.")]
        [SerializeField, Range(0.2f, 4f)] private float _minStepsPerSecond = 1.2f;

        [Tooltip("Shortest movement, in meters, that still starts a step instead of a shuffle.")]
        [FormerlySerializedAs("_minStepLength")] [SerializeField, Min(0.02f)] private float _minHalfStepLength = 0.0948f;

        [Tooltip("How far ahead of the body a foot is planted, as a share of the half step.")]
        [SerializeField, Range(0f, 2f)] private float _stepLeadShare = 1f;

        [Tooltip("How far past the allowed reach a foot must be dragged before it is treated as flight rather than a step.")]
        [SerializeField, Min(1f)] private float _flightThresholdShare = 2f;

        [Tooltip("Share of the step period the foot spends in the air rather than on the ground while walking. Below one half, so both feet share the ground between steps.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _swingShare = 0.35f;

        [Tooltip("Share of the step period the foot spends in the air while running. Above one half, so both feet leave the ground between steps.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _runSwingShare = 0.62f;

        [Tooltip("How quickly the gait turns from walking to running and back, in seconds.")]
        [SerializeField, Min(0.01f)] private float _runBlendTimeConstant = 0.15f;

        [Tooltip("Longest a single foot swing may take, in ticks.")]
        [SerializeField, Range(1, 30)] private int _maxSwingTicks = 6;

        [Tooltip("Shortest a single foot swing may take, in ticks.")]
        [SerializeField, Range(1, 30)] private int _minSwingTicks = 2;

        [Tooltip("Longest a single foot swing may take while running, in ticks. A running leg spends longer in the air than on the ground.")]
        [SerializeField, Range(1, 30)] private int _runMaxSwingTicks = 10;

        [Tooltip("Peak height of the arc a swinging foot travels, in meters.")]
        [SerializeField, Min(0f)] private float _swingArcHeight = 0.0948f;

        [Tooltip("Peak height of the arc a swinging foot travels while running, in meters. A running leg lifts higher.")]
        [SerializeField, Min(0f)] private float _runSwingArcHeight = 0.237f;

        [Tooltip("How far below the planted height a foot may sink before it looks for new ground, in meters.")]
        [SerializeField, Min(0f)] private float _maxFootGroundDrop = 0.0711f;

        [Tooltip("How far above the planted height a foot may be pushed by rising ground, in meters.")]
        [SerializeField, Min(0f)] private float _maxFootRise = 0.1185f;

        [Tooltip("How quickly a planted foot settles onto new ground height, in seconds. Smaller settles faster.")]
        [SerializeField, Min(0.005f)] private float _groundSettleTimeConstant = 0.04f;

        [Tooltip("How far a planted foot may stay turned away from the body before it is replanted, in degrees.")]
        [SerializeField, Range(5f, 90f)] private float _maxFootYawDrift = 30f;

        [Tooltip("The same limit while the body walks or runs, in degrees. Walking replants the feet anyway; a low limit adds short extra steps on every turn.")]
        [SerializeField, Range(5f, 180f)] private float _movingFootYawDrift = 30f;

        [Tooltip("A planted foot turned this far from the body steps at once, without waiting for the shortest step interval, in degrees. 180 turns it off.")]
        [SerializeField, Range(30f, 180f)] private float _turnStepYawDegrees = 180f;

        [Tooltip("A swinging foot whose landing heading is this far from the body heading picks a new landing point, in degrees. 180 turns it off. Without it a foot set before a sharp turn lands behind the body.")]
        [SerializeField, Range(10f, 180f)] private float _swingRetargetYawDegrees = 180f;

        [Tooltip("A body this far from its travel heading is catching up with it, in degrees: steps expect it to stop turning there and the travel direction to stay put. Closer than that, the body and its path turn together. 180 turns it off.")]
        [SerializeField, Range(5f, 180f)] private float _headingCatchUpDegrees = 180f;

        [Tooltip("How far ahead of the current turn a foot is aimed, in seconds. Keeps the stance from lagging in a spin.")]
        [SerializeField, Min(0f)] private float _footTurnLeadSeconds = 0.12f;

        [Tooltip("How far a foot is splayed out from the body direction while standing, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _maxFootYawOffsetDegrees = 25f;

        [Tooltip("How far above the foot the ground search starts, in meters.")]
        [SerializeField, Min(0f)] private float _groundProbeUp = 0.0593f;

        [Tooltip("How far below the foot the ground search reaches before giving up, in meters.")]
        [SerializeField, Min(0.1f)] private float _groundProbeDown = 1.4222f;

        [Tooltip("How far the toe points down while airborne, in degrees.")]
        [SerializeField, Range(0f, 80f)] private float _airToePitchDegrees = 35f;

        [Tooltip("How far the toe points down at the moment the foot leaves the ground, in degrees.")]
        [SerializeField, Range(0f, 80f)] private float _pushOffPitchDegrees = 22f;

        [Tooltip("How far a planted foot raises its heel, toe down, once the hips have passed far ahead of it, in degrees. Zero keeps planted feet flat.")]
        [SerializeField, Range(0f, 60f)] private float _heelOffPitchDegrees;

        [Tooltip("How far behind the hips a planted foot is when its heel is fully raised, as a share of leg reach.")]
        [SerializeField, Range(0.1f, 2f)] private float _heelOffReachShare = 0.7f;

        [Tooltip("How far a walking foot lifts its toe just before the heel touches down, in degrees.")]
        [SerializeField, Range(0f, 40f)] private float _heelStrikePitchDegrees;

        [Tooltip("How far a running foot points its toe down early in the swing, as the hidden shin folds up behind, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _runShinTuckPitchDegrees;

        [Tooltip("Distance from the ankle to the tip of the sole, at normal height. A raised heel pivots on it, so the ankle rises instead of the toe sinking into the ground. Zero pivots at the ankle.")]
        [SerializeField, Min(0f)] private float _toeLength;

        [Tooltip("Depth of the sole below the ankle, at normal height. Used with the toe length to keep a raised heel's toe on the ground.")]
        [SerializeField, Min(0f)] private float _soleDepth;

        [Tooltip("How quickly the toe angle follows its target, in seconds. Smaller follows faster.")]
        [SerializeField, Min(0.01f)] private float _pitchTimeConstant = 0.08f;

        [Tooltip("How far the feet are pulled up toward the hips while airborne, as a share of leg length.")]
        [SerializeField, Range(0.1f, 1f)] private float _airTuckShare = 0.72f;

        [Tooltip("Seconds over which a leg stretched on the ground at takeoff shortens to the standing leg length in the air.")]
        [SerializeField, Min(0.01f)] private float _takeoffStretchSeconds = 0.1f;

        [Tooltip("Seconds over which airborne feet keep the stride they had at takeoff, one ahead and one behind, before gathering under the hips.")]
        [SerializeField, Min(0.01f)] private float _airStrideReleaseSeconds = 0.4f;

        [Tooltip("How quickly a foot chases its target point, in seconds. Smaller chases harder.")]
        [SerializeField, Min(0.01f)] private float _chaseTimeConstant = 0.07f;

        [Tooltip("Distance in meters past which a foot jumps straight to its target instead of chasing it. Covers respawns and teleports.")]
        [SerializeField, Min(0.1f)] private float _teleportThreshold = 1.1852f;

        [Tooltip("How high above the body a pair of legs away from its center looks for ground, in meters. Lets the front legs of a long body step onto a ledge.")]
        [SerializeField, Min(0f)] private float _girdleProbeUp = 1.1f;

        [Tooltip("How quickly a pair of legs away from the body center follows a change of ground height, in seconds.")]
        [SerializeField, Min(0f)] private float _girdleHeightTimeConstant = 0.05f;

        [Tooltip("Change of ground height under a pair of legs, in meters, above which that pair hops instead of stepping.")]
        [SerializeField, Min(0.01f)] private float _girdleHopHeight = 0.3f;

        [Tooltip("How quickly a tucked foot follows its target while its pair of legs hops onto a ledge, in seconds. Smaller lands sooner.")]
        [SerializeField, Min(0.005f)] private float _hopChaseTimeConstant = 0.035f;

        [Tooltip("How long a turn has to last before a body with several pairs of legs plans its steps for it, in seconds. A course correction of one frame is not a turn. A biped ignores it.")]
        [SerializeField, Min(0.01f)] private float _steadyTurnTimeConstant = 0.1f;

        [Tooltip("Body speed at which a foot that a strike pose lifts only for weight is given back to the walker whole, in meters per second.")]
        [SerializeField, Min(0.01f)] private float _walkingFootSpeed = 0.6f;

        [Tooltip("How quickly such a foot is given to the walker or taken back as the body starts or stops, in seconds.")]
        [SerializeField, Min(0.01f)] private float _walkingFootTimeConstant = 0.12f;

        [Header("Walking up a step")]
        [Tooltip("How long the leading foot takes to step onto a ledge while the body walks up onto it, in seconds. About as long as the body rises.")]
        [SerializeField, Min(0.02f)] private float _stepUpSwingSeconds = 0.15f;

        [Tooltip("How far past the edge of the ledge a foot lands, in meters.")]
        [SerializeField, Min(0.02f)] private float _stepUpFootPastEdge = 0.15f;

        [Tooltip("How far ahead of the body the edge of a ledge is looked for while walking up onto it, in meters. The body starts rising before it reaches the wall.")]
        [SerializeField, Min(0.2f)] private float _stepUpSearchDistance = 1.6f;

        [Tooltip("How long a leg may stretch from the hip, in meters, while the body walks up a step: the foot below keeps its support, the foot going up reaches for the ledge. There are no visible thighs or shins, so a leg may stretch far past its bones.")]
        [SerializeField, Min(0.1f)] private float _stepUpLegReach = 2.5f;

        public float StanceHalfWidth => _stanceHalfWidth;

        public float MinFootSeparation => _minFootSeparation;

        public float MaxFootSideways => _maxFootSideways;

        public float LegReachShare => _legReachShare;

        public float FootClearanceShare => _footClearanceShare;

        public float MaxStepsPerSecond => _maxStepsPerSecond;

        public float MinStepsPerSecond => _minStepsPerSecond;

        public float StepReachUseShare => _stepReachUseShare;

        public float RelativeStepLength => _relativeStepLength;

        public float StepLengthSpeedExponent => _stepLengthSpeedExponent;

        public float MinHalfStepLength => _minHalfStepLength;

        public float StepLeadShare => _stepLeadShare;

        public float FlightThresholdShare => _flightThresholdShare;

        public float SwingShare => _swingShare;
        public int MaxSwingTicks => _maxSwingTicks;
        public int RunMaxSwingTicks => _runMaxSwingTicks;
        public int MinSwingTicks => _minSwingTicks;

        public float SwingArcHeight => _swingArcHeight;
        public float RunSwingShare => _runSwingShare;
        public float RunRelativeStepLength => _runRelativeStepLength;
        public float RunSwingArcHeight => _runSwingArcHeight;
        public float RunBlendTimeConstant => _runBlendTimeConstant;

        public float MaxFootGroundDrop => _maxFootGroundDrop;

        public float MaxFootYawDrift => _maxFootYawDrift;

        public float MovingFootYawDrift => _movingFootYawDrift;

        public float TurnStepYawDegrees => _turnStepYawDegrees;

        public float SwingRetargetYawDegrees => _swingRetargetYawDegrees;

        public float HeadingCatchUpDegrees => _headingCatchUpDegrees;

        public float FootTurnLeadSeconds => _footTurnLeadSeconds;
        public float MaxFootYawOffsetDegrees => _maxFootYawOffsetDegrees;
        public float MaxFootRise => _maxFootRise;

        public float GroundSettleTimeConstant => _groundSettleTimeConstant;

        public float GroundProbeUp => _groundProbeUp;

        public float GroundProbeDown => _groundProbeDown;

        public float AirToePitchDegrees => _airToePitchDegrees;
        public float PushOffPitchDegrees => _pushOffPitchDegrees;
        public float PitchTimeConstant => _pitchTimeConstant;

        public float HeelOffPitchDegrees => _heelOffPitchDegrees;

        public float HeelOffReachShare => _heelOffReachShare;

        public float HeelStrikePitchDegrees => _heelStrikePitchDegrees;

        public float RunShinTuckPitchDegrees => _runShinTuckPitchDegrees;

        public float ToeLength => _toeLength;

        public float SoleDepth => _soleDepth;

        public float AirTuckShare => _airTuckShare;

        public float TakeoffStretchSeconds => _takeoffStretchSeconds;

        public float AirStrideReleaseSeconds => _airStrideReleaseSeconds;

        public float ChaseTimeConstant => _chaseTimeConstant;

        public float TeleportThreshold => _teleportThreshold;

        public float GirdleProbeUp => _girdleProbeUp;

        public float GirdleHeightTimeConstant => _girdleHeightTimeConstant;

        public float GirdleHopHeight => _girdleHopHeight;

        public float HopChaseTimeConstant => _hopChaseTimeConstant;

        public float SteadyTurnTimeConstant => _steadyTurnTimeConstant;

        public float WalkingFootSpeed => _walkingFootSpeed;
        public float WalkingFootTimeConstant => _walkingFootTimeConstant;

        public float StepUpSwingSeconds => _stepUpSwingSeconds;

        public float StepUpFootPastEdge => _stepUpFootPastEdge;

        public float StepUpSearchDistance => _stepUpSearchDistance;

        public float StepUpLegReach => _stepUpLegReach;
    }
}

using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <remarks>
    /// Углы отсчитываются от позы покоя, в которой крыло расправлено горизонтально. Кости крыла идут от тела:
    /// плечо, предплечье, кисть.
    /// </remarks>
    [CreateAssetMenu(fileName = "WingAnimationSettings", menuName = "CubePG/Creatures/Wing Animation Settings")]
    public sealed class WingAnimationSettings : ScriptableObject
    {
        [Header("Wing beat")]
        [Tooltip("Wing beats per second while hovering.")]
        [Min(0.1f)]
        [SerializeField] private float _flapsPerSecond = 4f;

        [Tooltip("Extra wing beats per second for every m/s of flight speed.")]
        [Min(0f)]
        [SerializeField] private float _extraFlapsPerSpeed = 0.2f;

        [Tooltip("How high the wing goes at the top of the beat, in degrees above the flat rest pose.")]
        [Range(0f, 90f)]
        [SerializeField] private float _topDegrees = 55f;

        [Tooltip("How low the wing goes at the bottom of the beat, in degrees below the flat rest pose. Bats beat deeper than birds.")]
        [Range(0f, 90f)]
        [SerializeField] private float _bottomDegrees = 50f;

        [Tooltip("Pitch of the open wing at its shoulder, in degrees. Negative lowers the rear membrane edge beside the body. Fades out as the wing folds.")]
        [Range(-45f, 45f)]
        [SerializeField] private float _rootPitchDegrees;

        [Tooltip("Share of the wing beat spent going down.")]
        [Range(0.2f, 0.8f)]
        [SerializeField] private float _downstrokeShare = 0.5f;

        [Header("Folding on the way up")]
        [Tooltip("How early before the bottom of the beat the wing starts to fold, as a share of the beat.")]
        [Range(0f, 0.3f)]
        [SerializeField] private float _foldLeadShare = 0.08f;

        [Tooltip("How far the forearm swings back at the elbow in the middle of the up stroke, in degrees.")]
        [Range(0f, 120f)]
        [SerializeField] private float _elbowFoldDegrees = 55f;

        [Tooltip("How far the hand swings back at the wrist in the middle of the up stroke, in degrees.")]
        [Range(0f, 150f)]
        [SerializeField] private float _wristFoldDegrees = 75f;

        [Tooltip("How far the hand curls up towards the body in the middle of the up stroke, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float _handCurlDegrees = 30f;

        [Tooltip("How far the hand turns palm up in the middle of the up stroke, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float _handTwistDegrees = 35f;

        [Header("Folded on the ground")]
        [Tooltip("How far the folded wing hangs down along the body, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float _foldDroopDegrees = 70f;

        [Tooltip("How far the forearm and the hand fold back onto the shoulder, in degrees.")]
        [Range(0f, 180f)]
        [SerializeField] private float _foldBackDegrees = 150f;

        [Tooltip("How quickly the wings fold after landing and open before take off, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _foldTimeConstant = 0.15f;

        [Header("Body in flight")]
        [Tooltip("Nose up while hovering, in degrees. Bats hang almost upright in slow flight.")]
        [Range(0f, 80f)]
        [SerializeField] private float _hoverPitchDegrees = 30f;

        [Tooltip("Nose up at cruise speed, in degrees.")]
        [Range(-30f, 60f)]
        [SerializeField] private float _cruisePitchDegrees = 5f;

        [Tooltip("Speed at which the body has levelled out to the cruise pitch, in m/s.")]
        [Min(0.1f)]
        [SerializeField] private float _cruiseSpeed = 5f;

        [Tooltip("How high the body rises on every down stroke, in meters.")]
        [Min(0f)]
        [SerializeField] private float _bodyBobHeight = 0.06f;

        [Tooltip("How far the body rocks nose up and down with every wing beat, in degrees. The hips follow the wings.")]
        [Range(0f, 30f)]
        [SerializeField] private float _bodyRockDegrees = 5f;

        [Tooltip("Bank into a turn for every m/s² of sideways acceleration, in degrees.")]
        [Min(0f)]
        [SerializeField] private float _bankPerAcceleration = 5f;

        [Tooltip("Largest bank into a turn, in degrees.")]
        [Range(0f, 80f)]
        [SerializeField] private float _maxBankDegrees = 35f;

        [Tooltip("How quickly bank and pitch follow the flight, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _attitudeTimeConstant = 0.2f;

        [Tooltip("How much the head keeps level while the body rocks, from 0 to 1.")]
        [Range(0f, 1f)]
        [SerializeField] private float _headSteadyShare = 0.8f;

        [Header("Legs in flight")]
        [Tooltip("How far the legs swing back from hanging straight down, in degrees. The membrane runs from the wing to the ankles.")]
        [Range(0f, 120f)]
        [SerializeField] private float _legTrailDegrees = 45f;

        [Tooltip("How far the legs spread to the sides, in degrees.")]
        [Range(0f, 60f)]
        [SerializeField] private float _legSplayDegrees = 20f;

        [Tooltip("How far the legs swing up and down with every wing beat, in degrees.")]
        [Range(0f, 45f)]
        [SerializeField] private float _legSwingDegrees = 12f;

        public float FlapsPerSecond => _flapsPerSecond;
        public float ExtraFlapsPerSpeed => _extraFlapsPerSpeed;
        public float TopDegrees => _topDegrees;
        public float BottomDegrees => _bottomDegrees;
        public float RootPitchDegrees => _rootPitchDegrees;
        public float DownstrokeShare => _downstrokeShare;
        public float FoldLeadShare => _foldLeadShare;
        public float ElbowFoldDegrees => _elbowFoldDegrees;
        public float WristFoldDegrees => _wristFoldDegrees;
        public float HandCurlDegrees => _handCurlDegrees;
        public float HandTwistDegrees => _handTwistDegrees;
        public float FoldDroopDegrees => _foldDroopDegrees;
        public float FoldBackDegrees => _foldBackDegrees;
        public float FoldTimeConstant => _foldTimeConstant;
        public float HoverPitchDegrees => _hoverPitchDegrees;
        public float CruisePitchDegrees => _cruisePitchDegrees;
        public float CruiseSpeed => _cruiseSpeed;
        public float BodyBobHeight => _bodyBobHeight;
        public float BodyRockDegrees => _bodyRockDegrees;
        public float BankPerAcceleration => _bankPerAcceleration;
        public float MaxBankDegrees => _maxBankDegrees;
        public float AttitudeTimeConstant => _attitudeTimeConstant;
        public float HeadSteadyShare => _headSteadyShare;
        public float LegTrailDegrees => _legTrailDegrees;
        public float LegSplayDegrees => _legSplayDegrees;
        public float LegSwingDegrees => _legSwingDegrees;
    }
}

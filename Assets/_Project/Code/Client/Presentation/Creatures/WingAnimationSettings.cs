using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>Как машут крылья и как держится корпус в полёте. Одна часть настроек вида, рядом с ногами.</summary>
    /// <remarks>
    /// Углы отсчитываются от позы покоя, в которой крыло расправлено горизонтально. Кости крыла идут
    /// от тела: первая — плечо, вторая — предплечье, остальные — кисть. Каждая следующая отстаёт
    /// от предыдущей по фазе, и крыло гнётся волной, а не машет доской.
    /// </remarks>
    [CreateAssetMenu(fileName = "WingAnimationSettings", menuName = "CubePG/Creatures/Wing Animation Settings")]
    public sealed class WingAnimationSettings : ScriptableObject
    {
        [Header("Flap")]
        [Tooltip("Wing beats per second while hovering.")]
        [Min(0.1f)]
        [SerializeField] private float _flapsPerSecond = 2.5f;

        [Tooltip("Extra wing beats per second for every m/s of flight speed.")]
        [Min(0f)]
        [SerializeField] private float _extraFlapsPerSpeed = 0.2f;

        [Tooltip("How far the whole wing swings up and down from its middle position, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float _flapDegrees = 45f;

        [Tooltip("Middle position of the wing beat above the flat rest pose, in degrees.")]
        [Range(-45f, 45f)]
        [SerializeField] private float _raisedDegrees = 10f;

        [Tooltip("How far the forearm bends on top of the shoulder swing, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float _forearmBendDegrees = 25f;

        [Tooltip("How far the hand bends on top of the forearm, in degrees.")]
        [Range(0f, 90f)]
        [SerializeField] private float _handBendDegrees = 30f;

        [Tooltip("How much each bone further from the body lags behind the previous one, as a share of a wing beat.")]
        [Range(0f, 0.5f)]
        [SerializeField] private float _lagShare = 0.12f;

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
        [Tooltip("How high the body rises on every down stroke, in meters.")]
        [Min(0f)]
        [SerializeField] private float _bodyBobHeight = 0.05f;

        [Tooltip("Bank into a turn for every m/s² of sideways acceleration, in degrees.")]
        [Min(0f)]
        [SerializeField] private float _bankPerAcceleration = 5f;

        [Tooltip("Largest bank into a turn, in degrees.")]
        [Range(0f, 80f)]
        [SerializeField] private float _maxBankDegrees = 35f;

        [Tooltip("Nose down for every m/s of flight speed, in degrees.")]
        [Min(0f)]
        [SerializeField] private float _pitchPerSpeed = 3f;

        [Tooltip("Largest nose down, in degrees.")]
        [Range(0f, 80f)]
        [SerializeField] private float _maxPitchDegrees = 20f;

        [Tooltip("How quickly bank and pitch follow the flight, in seconds.")]
        [Min(0.01f)]
        [SerializeField] private float _attitudeTimeConstant = 0.2f;

        public float FlapsPerSecond => _flapsPerSecond;
        public float ExtraFlapsPerSpeed => _extraFlapsPerSpeed;
        public float FlapDegrees => _flapDegrees;
        public float RaisedDegrees => _raisedDegrees;
        public float ForearmBendDegrees => _forearmBendDegrees;
        public float HandBendDegrees => _handBendDegrees;
        public float LagShare => _lagShare;
        public float FoldDroopDegrees => _foldDroopDegrees;
        public float FoldBackDegrees => _foldBackDegrees;
        public float FoldTimeConstant => _foldTimeConstant;
        public float BodyBobHeight => _bodyBobHeight;
        public float BankPerAcceleration => _bankPerAcceleration;
        public float MaxBankDegrees => _maxBankDegrees;
        public float PitchPerSpeed => _pitchPerSpeed;
        public float MaxPitchDegrees => _maxPitchDegrees;
        public float AttitudeTimeConstant => _attitudeTimeConstant;
    }
}

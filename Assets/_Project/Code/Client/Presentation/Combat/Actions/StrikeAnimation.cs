using _Project.Code.Client.Presentation.Characters.Hands;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    [CreateAssetMenu(fileName = "StrikeAnimation", menuName = "VoxTerra/Combat/Animation/Strike")]
    public sealed class StrikeAnimation : ActionAnimation
    {
        [Tooltip("Pose of the strike: one track phase per action phase — windup, active, recovery, finish.")]
        [SerializeField] private PoseTrack _track;

        [Tooltip("Whether this strike draws the weapon out of its sheath. A property of the strike, not of the weapon: only the first strike of the katana combo draws.")]
        [SerializeField] private bool _drawsFromSheath;

        [Tooltip("Whether the second hand joins the grip on this strike. The first two katana strikes are one handed; only the third is not.")]
        [SerializeField] private bool _isTwoHandedGrip;

        [Tooltip("Phases of a two handed strike in which the second hand lets go of the grip, like a one handed windup before both hands take the club.")]
        [SerializeField] private CombatActionPhaseMask _oneHandedPhases;

        [Tooltip("How long the second hand takes to reach the grip, in seconds. Zero puts it there at once. A long arm crossing a wide body needs the time, or the hand jumps.")]
        [SerializeField, Min(0f)] private float _gripReachSeconds;

        [Tooltip("How far the second hand swings out from the straight way to the grip at its middle, in meters at the natural character size, along the body: x to the right, y up, z forward. Keeps the hand out of a wide body.")]
        [SerializeField] private Vector3 _gripReachArc;

        [Tooltip("Shape of empty hands during the windup of a strike without a weapon. A fist for a punch or kick, a pinch for a thrown knife.")]
        [SerializeField] private HandShape _emptyHandShape = HandShape.Fist;

        [Tooltip("Shape of empty hands from the active phase on, after a thrown item leaves the hand.")]
        [SerializeField] private HandShape _releasedHandShape = HandShape.Fist;

        [Tooltip("Whether this strike puts the weapon back into its sheath while it holds the final pose. True for the last strike of a combo, so the combo ends where it began.")]
        [SerializeField] private bool _sheathesOnFinish;

        public PoseTrack Track => _track;

        public override bool HasMotion => _track != null;
        public bool DrawsFromSheath => _drawsFromSheath;
        public bool IsTwoHandedGrip => _isTwoHandedGrip;
        public CombatActionPhaseMask OneHandedPhases => _oneHandedPhases;
        public float GripReachSeconds => _gripReachSeconds;
        public Vector3 GripReachArc => _gripReachArc;
        public bool SheathesOnFinish => _sheathesOnFinish;
        public HandShape EmptyHandShape => _emptyHandShape;
        public HandShape ReleasedHandShape => _releasedHandShape;

        internal void Configure(PoseTrack track)
        {
            _track = track;
        }

        public StrikeAnimation WithIsTwoHandedGrip(bool isTwoHanded = true)
        {
            _isTwoHandedGrip = isTwoHanded;

            return this;
        }

        public bool IsTwoHandedIn(CombatActionPhase phase)
        {
            return _isTwoHandedGrip && default(CombatActionPhases).Contains(_oneHandedPhases, phase) == false;
        }

        public StrikeAnimation WithOneHandedPhases(CombatActionPhaseMask phases)
        {
            _oneHandedPhases = phases;

            return this;
        }

        public StrikeAnimation WithGripReach(float seconds, Vector3 arc)
        {
            _gripReachSeconds = seconds;
            _gripReachArc = arc;

            return this;
        }
    }
}

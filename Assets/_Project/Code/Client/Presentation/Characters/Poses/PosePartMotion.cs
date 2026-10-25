using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    [Serializable]
    public sealed class PosePartMotion
    {
        internal const string PART_FIELD = nameof(_part);
        internal const string FROM_FIELD = nameof(_from);
        internal const string TO_FIELD = nameof(_to);
        internal const string ARC_FIELD = nameof(_arc);
        internal const string TIP_ARC_FIELD = nameof(_tipArc);
        internal const string HAS_REACH_LIMIT_FIELD = nameof(_hasReachLimit);
        internal const string KEEPS_WALKER_STANCE_FIELD = nameof(_keepsWalkerStance);
        internal const string POINT_CYCLES_FIELD = nameof(_pointCycles);
        internal const string ANGLE_CYCLES_FIELD = nameof(_angleCycles);
        internal const string ANCHOR_FIELD = nameof(_anchor);
        internal const string POINT_FRAME_FIELD = nameof(_pointFrame);
        internal const string ROTATION_FRAME_FIELD = nameof(_rotationFrame);
        internal const string POINT_SCALE_FIELD = nameof(_pointScale);
        internal const string REACH_MODE_FIELD = nameof(_reachMode);
        internal const string PIVOT_FIELD = nameof(_pivot);
        internal const string LEAN_INPUT_SHARE_FIELD = nameof(_leanInputShare);
        internal const string AXIS_Y_FIELD = nameof(_axisY);
        internal const string GRAVITY_Y_FIELD = nameof(_gravityY);
        internal const string ANKLE_BACK_FIELD = nameof(_ankleBack);
        internal const string REACH_DISTANCE_FIELD = nameof(_reachDistance);
        internal const string POINT_PROGRESS_FIELD = nameof(_pointProgress);
        internal const string ANGLE_PROGRESS_FIELD = nameof(_angleProgress);
        internal const string HAS_TO_ANCHOR_FIELD = nameof(_hasToAnchor);
        internal const string TO_ANCHOR_FIELD = nameof(_toAnchor);
        internal const string FROM_FALLBACK_FIELD = nameof(_fromFallback);
        internal const string HEAD_MODE_FIELD = nameof(_headMode);

        [Tooltip("Which part of the body this moves.")]
        [SerializeField] private PosePart _part;

        [Tooltip("What the point of each key is measured from: the body, or a place the code finds, like the ground under the point.")]
        [SerializeField] private PoseSpace _space;

        [Tooltip("Key the phase starts from.")]
        [SerializeField] private PosePartKey _from = new PosePartKey();

        [Tooltip("Key the phase ends at.")]
        [SerializeField] private PosePartKey _to = new PosePartKey();

        [Tooltip("How far the point bows away from the straight line between the two keys, in meters. This is what makes a cut an arc rather than a slide.")]
        [SerializeField] private Vector3 _arc;

        [Tooltip("How far the tip of the held weapon bows away from its straight line, in meters. The same value as the arc of the hand turns the weapon evenly from one direction to the other.")]
        [SerializeField] private Vector3 _tipArc;

        [Tooltip("Keep the hand or the foot within the natural length of its limb. Leave off where the pose stretches the limb on purpose.")]
        [SerializeField] private bool _hasReachLimit;

        [Tooltip("Keep the heading the walker gave this foot and measure its reach from the walker's hip. Used by kicks: the other foot still stands on the walker.")]
        [SerializeField] private bool _keepsWalkerStance;

        [SerializeField] private PosePointCycle[] _pointCycles = Array.Empty<PosePointCycle>();
        [SerializeField] private PoseAngleCycle[] _angleCycles = Array.Empty<PoseAngleCycle>();
        [SerializeField] private PoseAnchor _anchor;
        [SerializeField] private PosePointFrame _pointFrame;
        [SerializeField] private PosePointFrame _rotationFrame;
        [SerializeField] private PosePointScale _pointScale;
        [SerializeField] private PoseReachMode _reachMode;
        [SerializeField] private PosePointPivot _pivot;
        [SerializeField] private float _leanInputShare;
        [SerializeField] private Vector3 _axisY = Vector3.down;
        [SerializeField] private float _gravityY;
        [SerializeField, Min(0f)] private float _ankleBack;
        [SerializeField, Min(0f)] private float _reachDistance;
        [SerializeField] private PoseProgress _pointProgress = new PoseProgress();
        [SerializeField] private PoseProgress _angleProgress = new PoseProgress();
        [SerializeField] private bool _hasToAnchor;
        [SerializeField] private PoseAnchor _toAnchor;
        [SerializeField] private PosePointFallback _fromFallback;
        [SerializeField] private PoseHeadMode _headMode;

        [Tooltip("The foot is lifted only to show weight: while the body walks, the walker keeps it. Leave off for a kick, which has to land while walking.")]
        [SerializeField] private bool _yieldsToWalking;

        public PosePartMotion(PosePart part, PosePartKey from, PosePartKey to)
        {
            _part = part;
            _from = from;
            _to = to;
        }

        public PosePartMotion(PosePart part, PosePartKey key) : this(part, key, key)
        {
        }

        public PosePointCycle[] PointCycles => _pointCycles ?? Array.Empty<PosePointCycle>();
        public PoseAngleCycle[] AngleCycles => _angleCycles ?? Array.Empty<PoseAngleCycle>();
        public PoseAnchor Anchor => _anchor;
        public PosePointFrame PointFrame => _pointFrame;
        public PosePointFrame RotationFrame => _rotationFrame;
        public PosePointScale PointScale => _pointScale;
        public PoseReachMode ReachMode => _reachMode;
        public PosePointPivot Pivot => _pivot;
        public float LeanInputShare => _leanInputShare;
        public Vector3 AxisY => _axisY;
        public float GravityY => _gravityY;
        public float AnkleBack => _ankleBack;
        public float ReachDistance => _reachDistance;
        public PoseProgress PointProgress => _pointProgress;
        public PoseProgress AngleProgress => _angleProgress;
        public bool HasToAnchor => _hasToAnchor;
        public PoseAnchor ToAnchor => _hasToAnchor ? _toAnchor : _anchor;
        public PosePointFallback FromFallback => _fromFallback;
        public PoseHeadMode HeadMode => _headMode;
        public bool YieldsToWalking => _yieldsToWalking;

        public PosePart Part => _part;

        public PoseSpace Space => _space;

        public PosePartKey From => _from;

        public PosePartKey To => _to;

        public Vector3 Arc => _arc;

        public Vector3 TipArc => _tipArc;

        public bool HasReachLimit => _hasReachLimit;

        public bool KeepsWalkerStance => _keepsWalkerStance;

        public PosePartMotion WithSpace(PoseSpace space)
        {
            _space = space;

            return this;
        }

        public PosePartMotion WithArc(Vector3 arc)
        {
            _arc = arc;

            return this;
        }

        public PosePartMotion WithTipArc(Vector3 tipArc)
        {
            _tipArc = tipArc;

            return this;
        }

        public PosePartMotion WithReachLimit()
        {
            _hasReachLimit = true;

            return this;
        }

        public PosePartMotion WithWalkerStance()
        {
            _keepsWalkerStance = true;

            return this;
        }

        public PosePartMotion WithPointCycles(params PosePointCycle[] cycles)
        {
            _pointCycles = cycles;

            return this;
        }

        public PosePartMotion WithAngleCycles(params PoseAngleCycle[] cycles)
        {
            _angleCycles = cycles;

            return this;
        }

        public PosePartMotion FromAnchor(PoseAnchor anchor, PosePointFrame frame = PosePointFrame.Root)
        {
            _anchor = anchor;
            _pointFrame = frame;
            _rotationFrame = frame;

            return this;
        }

        public PosePartMotion WithRotationFrame(PosePointFrame frame)
        {
            _rotationFrame = frame;

            return this;
        }

        public PosePartMotion WithLegScale(Vector3 axisY, float gravityY = 0f)
        {
            _pointScale = PosePointScale.Leg;
            _axisY = axisY;
            _gravityY = gravityY;

            return this;
        }

        public PosePartMotion WithReach(PoseReachMode mode, float distance = 0f)
        {
            _reachMode = mode;
            _reachDistance = distance;

            return this;
        }

        public PosePartMotion WithAnklePivot(float back)
        {
            _pivot = PosePointPivot.Ankle;
            _ankleBack = back;

            return this;
        }

        public PosePartMotion WithLeanInput(float share)
        {
            _leanInputShare = share;

            return this;
        }

        public PosePartMotion WithPointProgress(PoseProgress progress)
        {
            _pointProgress = progress;

            return this;
        }

        public PosePartMotion WithAngleProgress(PoseProgress progress)
        {
            _angleProgress = progress;

            return this;
        }

        public PosePartMotion WithToAnchor(PoseAnchor anchor)
        {
            _hasToAnchor = true;
            _toAnchor = anchor;

            return this;
        }

        public PosePartMotion WithFromFallback(PosePointFallback fallback)
        {
            _fromFallback = fallback;

            return this;
        }

        public PosePartMotion WithHeadOnly()
        {
            _headMode = PoseHeadMode.HeadOnly;

            return this;
        }

        public PosePartMotion YieldingToWalking()
        {
            _yieldsToWalking = true;

            return this;
        }
    }
}

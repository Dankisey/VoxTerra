using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollStrikeTrack
    {
        private const float RAISE_END_SHARE = 0.8f;

        private const float ACTIVE_EASE = 0.6f;
        private const float FINISH_EASE = 0.7f;

        private const float LEAN_BACK = -14f;
        private const float FOOT_LIFT_START_SHARE = 0.45f;
        private const float BENT_LEAN = 50f;
        private const float TORSO_CURL = 6f;
        private const float HEAD_UP = -6f;
        private const float HEAD_FORWARD = -6f;

        private const float FIRST_TUG_START = 0.375f;
        private const float FIRST_TUG_SHARE = 0.25f;
        private const float FIRST_TUG_LEAN = 5f;
        private const float TUG_RETURN_SHARE = 0.3f;
        private const float LAST_TUG_SHARE = 0.3f;
        private const float LAST_TUG_LEAN = 10f;
        private const float HALF = 0.5f;
        private const float LAST_TUG_START = 1f - LAST_TUG_SHARE * HALF;
        private readonly Vector3 _firstTugPull = new Vector3(0f, 0.03f, -0.06f);
        private readonly Vector3 _firstTugHips = new Vector3(0f, 0f, -0.03f);
        private readonly Vector3 _lastTugPull = new Vector3(0f, 0.07f, -0.14f);
        private readonly Vector3 _lastTugHips = new Vector3(0f, 0f, -0.06f);

        private readonly Vector3 _hipsBack = new Vector3(0f, 0.375f, -0.03f);
        private readonly Vector3 _liftedFoot = new Vector3(0f, 0.14f, 0.05f);
        private readonly Vector3 _stompFoot = new Vector3(0f, 0f, 0.18f);
        private readonly Vector3 _hipsBent = new Vector3(0f, 0.25f, -0.05f);

        private readonly Vector3 _raisedHand = new Vector3(0.3f, 1.95f, 0f);
        private readonly Vector3 _raisedClub = new Vector3(0f, 0.45f, -0.89f);
        private readonly Vector3 _slammedHand = new Vector3(0.2f, 0.4f, 1.55f);
        private readonly Vector3 _slammedClub = new Vector3(0f, -0.314f, 0.949f);

        private readonly Vector3 _freeHandOnSlammedClub = new Vector3(0.2f, 0.544f, 1.287f);
        private readonly Vector3 _freeHandLetGoArc = new Vector3(-0.65f, 0.2f, 0.6f);

        private readonly Vector3 _raiseHandArc = new Vector3(0f, 0.2f, 0.1f);
        private readonly Vector3 _raiseTipArc = new Vector3(0f, 0.6f, 0f);
        private readonly Vector3 _slamHandArc = new Vector3(0f, 0.55f, 0.6f);
        private readonly Vector3 _slamTipArc = new Vector3(0f, 1.9f, 0.35f);
        private readonly Vector3 _yankHandArc = new Vector3(0.1f, 0.3f, 0.1f);
        private readonly Vector3 _yankTipArc = new Vector3(0.1f, 1.5f, 0f);
        private readonly PoseTrackFactory _poseTrackFactory = new PoseTrackFactory();
        private readonly TrollPoseParts _trollPoseParts = new TrollPoseParts();
        public PoseTrack Create()
        {
            return _poseTrackFactory.Create(Windup(), Active(), Recovery(), Finish());
        }

        private PoseTrackPhase Windup()
        {
            PoseProgress raise = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, RAISE_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress footLift = new PoseProgress(PoseProgressSource.Phase).WithRange(FOOT_LIFT_START_SHARE, RAISE_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);

            return new PoseTrackPhase(
                "Windup",
                _trollPoseParts.Paced(_trollPoseParts.Hips(_trollPoseParts.HipsRest, _hipsBack, 0f, LEAN_BACK), raise),
                _trollPoseParts.Paced(_trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)), raise),
                _trollPoseParts.Paced(_trollPoseParts.Head(0f, HEAD_UP), raise),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(_trollPoseParts.GuardHand, _trollPoseParts.GuardClub, _raisedHand, _raisedClub, _raiseHandArc, _raiseTipArc), raise),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _liftedFoot), footLift).YieldingToWalking()
            );
        }

        private PoseTrackPhase Active()
        {
            return new PoseTrackPhase(
                    "Active",
                _trollPoseParts.Hips(_hipsBack, _hipsBent, LEAN_BACK, BENT_LEAN),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(TORSO_CURL)),
                _trollPoseParts.Head(HEAD_UP, HEAD_FORWARD),
                _trollPoseParts.Club(_raisedHand, _raisedClub, _slammedHand, _slammedClub, _slamHandArc, _slamTipArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, _liftedFoot, _stompFoot).YieldingToWalking()
                )
                .WithEase(ACTIVE_EASE);
        }

        private PoseTrackPhase Recovery()
        {
            return new PoseTrackPhase(
                "Recovery",
                _trollPoseParts.Hips(_hipsBent, _hipsBent, BENT_LEAN, BENT_LEAN)
                    .WithPointCycles(FirstTug(_firstTugHips), LastTug(_lastTugHips))
                    .WithAngleCycles(FirstTugLean(), LastTugLean()),
                _trollPoseParts.Torso(_trollPoseParts.Lean(TORSO_CURL), _trollPoseParts.Lean(TORSO_CURL)),
                _trollPoseParts.Head(HEAD_FORWARD, HEAD_FORWARD),
                _trollPoseParts.Club(_slammedHand, _slammedClub, _slammedHand, _slammedClub, Vector3.zero, Vector3.zero)
                    .WithPointCycles(FirstTug(_firstTugPull), LastTug(_lastTugPull)),
                _trollPoseParts.Foot(PosePart.LeftFoot, _stompFoot, _stompFoot).YieldingToWalking()
            );
        }

        private PoseTrackPhase Finish()
        {
            return new PoseTrackPhase(
                    "Finish",
                _trollPoseParts.Hips(_hipsBent, _trollPoseParts.HipsRest, BENT_LEAN, 0f),
                _trollPoseParts.Torso(_trollPoseParts.Lean(TORSO_CURL), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Head(HEAD_FORWARD, 0f),
                _trollPoseParts.Club(_slammedHand, _slammedClub, _trollPoseParts.GuardHand, _trollPoseParts.GuardClub, _yankHandArc, _yankTipArc),
                _trollPoseParts.FreeHand(_freeHandOnSlammedClub, _trollPoseParts.FreeHandRest, _freeHandLetGoArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, _stompFoot, Vector3.zero).YieldingToWalking()
                )
                .WithEase(FINISH_EASE);
        }

        private PosePointCycle FirstTug(Vector3 pull)
        {
            return new PosePointCycle(pull)
                .WithNegativeAmplitude(pull * TUG_RETURN_SHARE)
                .WithPulse(FIRST_TUG_SHARE)
                .WithOffset(-FIRST_TUG_START);
        }

        private PoseAngleCycle FirstTugLean()
        {
            return new PoseAngleCycle(PoseAngleChannel.Lean, -FIRST_TUG_LEAN)
                .WithNegativeAmplitude(-FIRST_TUG_LEAN * TUG_RETURN_SHARE)
                .WithPulse(FIRST_TUG_SHARE)
                .WithOffset(-FIRST_TUG_START);
        }

        // Suppress recoil so pulse wrapping cannot move the body at recovery start.
        private PosePointCycle LastTug(Vector3 pull)
        {
            return new PosePointCycle(pull)
                .WithNegativeAmplitude(Vector3.zero)
                .WithPulse(LAST_TUG_SHARE)
                .WithOffset(-LAST_TUG_START);
        }

        private PoseAngleCycle LastTugLean()
        {
            return new PoseAngleCycle(PoseAngleChannel.Lean, -LAST_TUG_LEAN)
                .WithNegativeAmplitude(0f)
                .WithPulse(LAST_TUG_SHARE)
                .WithOffset(-LAST_TUG_START);
        }
    }
}

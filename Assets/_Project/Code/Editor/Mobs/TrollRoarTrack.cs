using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollRoarTrack
    {
        private const float WIND_LEAN = -45f;
        private const float ROAR_LEAN = 25f;
        private const float WIND_HEAD_LEAN = -50f;
        private const float ROAR_HEAD_LEAN = 12f;
        private const float JAW_READY_DEGREES = 6f;
        private const float JAW_OPEN_DEGREES = 38f;
        private const float HEAD_SWING_DEGREES = 28f;
        private const float RETURN_START_SHARE = 60f / 72f;
        private const float STRIKE_EASE = 0.3f;
        private const float WIND_EASE = 0.8f;
        private const float WIND_BACK_START_SHARE = 0.2f;
        private const float BRACE_END_SHARE = 0.35f;
        private const float CROUCH_PULSE_SHARE = 0.3f;
        private const float ARC_MIDPOINT_SCALE = 2f;

        private readonly Vector3 _windHips = new Vector3(0f, 0.46f, -0.12f);
        private readonly Vector3 _roarHips = new Vector3(0f, 0.4f, 0.08f);
        private readonly Vector3 _crouchDip = new Vector3(0f, -0.08f, 0f);
        private readonly Vector3 _roarHeadShift = new Vector3(0f, 0f, 0.125f);
        private readonly Vector3 _windHand = new Vector3(-1.05f, 1.1f, -0.45f);
        private readonly Vector3 _roarHand = new Vector3(-1.15f, 1.05f, 0.7f);
        private readonly Vector3 _leftBrace = new Vector3(-0.16f, 0f, 0.3f);
        private readonly Vector3 _rightBrace = new Vector3(0.16f, 0f, -0.3f);
        private readonly Vector3 _handArc = new Vector3(-0.08f, 0.1f, 0f);
        private readonly PoseTrackFactory _poseTrackFactory = new PoseTrackFactory();
        private readonly TrollPoseParts _trollPoseParts = new TrollPoseParts();
        public PoseTrack Create()
        {
            PoseProgress windBack = new PoseProgress(PoseProgressSource.Phase)
                .WithRange(WIND_BACK_START_SHARE, 1f)
                .WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress bracing = new PoseProgress(PoseProgressSource.Phase)
                .WithRange(0f, BRACE_END_SHARE)
                .WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress returning = new PoseProgress(PoseProgressSource.Phase)
                .WithRange(RETURN_START_SHARE, 1f)
                .WithCurve(PoseProgressCurve.SmoothStep);

            PoseTrackPhase windup = new PoseTrackPhase(
                    "Windup",
                _trollPoseParts.Paced(_trollPoseParts.Hips(_trollPoseParts.HipsRest, _windHips, 0f, WIND_LEAN), windBack)
                        .WithPointCycles(CrouchDip()),
                _trollPoseParts.Paced(Head(0f, WIND_HEAD_LEAN, Vector3.zero, Vector3.zero), windBack),
                _trollPoseParts.Paced(Jaw(0f, JAW_READY_DEGREES), windBack),
                _trollPoseParts.Paced(Club(_trollPoseParts.HipsRest, 0f, _windHips, WIND_LEAN), windBack)
                        .WithPointCycles(CrouchDip()),
                _trollPoseParts.FreeHand(_trollPoseParts.FreeHandRest, _windHand, _handArc),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _leftBrace), bracing),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.RightFoot, Vector3.zero, _rightBrace), bracing)
                )
                .WithEase(WIND_EASE);
            PoseTrackPhase active = new PoseTrackPhase(
                    "Active",
                _trollPoseParts.Hips(_windHips, _roarHips, WIND_LEAN, ROAR_LEAN),
                    Head(WIND_HEAD_LEAN, ROAR_HEAD_LEAN, Vector3.zero, _roarHeadShift),
                    Jaw(JAW_READY_DEGREES, JAW_OPEN_DEGREES),
                    Club(_windHips, WIND_LEAN, _roarHips, ROAR_LEAN),
                _trollPoseParts.FreeHand(_windHand, _roarHand, _handArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, _leftBrace, _leftBrace),
                _trollPoseParts.Foot(PosePart.RightFoot, _rightBrace, _rightBrace)
                )
                .WithEase(STRIKE_EASE);
            PoseTrackPhase recovery = new PoseTrackPhase(
                "Recovery",
                _trollPoseParts.Paced(_trollPoseParts.Hips(_roarHips, _trollPoseParts.HipsRest, ROAR_LEAN, 0f), returning),
                _trollPoseParts.Paced(Head(ROAR_HEAD_LEAN, 0f, _roarHeadShift, Vector3.zero), returning)
                    .WithAngleCycles(new PoseAngleCycle(PoseAngleChannel.Twist, HEAD_SWING_DEGREES).WithPulse(RETURN_START_SHARE)),
                _trollPoseParts.Paced(Jaw(JAW_OPEN_DEGREES, 0f), returning),
                _trollPoseParts.Paced(Club(_roarHips, ROAR_LEAN, _trollPoseParts.HipsRest, 0f), returning),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_roarHand, _trollPoseParts.FreeHandRest, _handArc), returning),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, _leftBrace, Vector3.zero), returning),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.RightFoot, _rightBrace, Vector3.zero), returning)
            );
            PoseTrackPhase finish = new PoseTrackPhase(
                "Finish",
                _trollPoseParts.Hips(_trollPoseParts.HipsRest, _trollPoseParts.HipsRest, 0f, 0f),
                Head(0f, 0f, Vector3.zero, Vector3.zero),
                Jaw(0f, 0f),
                _trollPoseParts.Club(
                    _trollPoseParts.GuardHand,
                    _trollPoseParts.GuardClub,
                    _trollPoseParts.GuardHand,
                    _trollPoseParts.GuardClub, Vector3.zero, Vector3.zero)
            );

            return _poseTrackFactory.Create(windup, active, recovery, finish);
        }

        private PosePartMotion Head(float fromLean, float toLean, Vector3 fromPoint, Vector3 toPoint)
        {
            return new PosePartMotion(PosePart.Head, new PosePartKey(fromPoint).WithLean(fromLean), new PosePartKey(toPoint).WithLean(toLean));
        }

        private PosePartMotion Jaw(float fromDegrees, float toDegrees)
        {
            return new PosePartMotion(PosePart.Jaw, _trollPoseParts.Lean(fromDegrees), _trollPoseParts.Lean(toDegrees));
        }

        private Vector3 ClubHandOf(Vector3 hips, Quaternion turn)
        {
            return hips + turn * (_trollPoseParts.GuardHand - _trollPoseParts.HipsRest);
        }

        private PosePointCycle CrouchDip()
        {
            return new PosePointCycle(_crouchDip).WithNegativeAmplitude(Vector3.zero).WithPulse(CROUCH_PULSE_SHARE);
        }

        private PosePartMotion Club(Vector3 fromHips, float fromLean, Vector3 toHips, float toLean)
        {
            const float HALF = 0.5f;
            Quaternion fromTurn = Quaternion.AngleAxis(fromLean, Vector3.right);
            Quaternion toTurn = Quaternion.AngleAxis(toLean, Vector3.right);
            Quaternion middleTurn = Quaternion.AngleAxis(Mathf.Lerp(fromLean, toLean, HALF), Vector3.right);
            Vector3 fromHand = ClubHandOf(fromHips, fromTurn);
            Vector3 toHand = ClubHandOf(toHips, toTurn);
            Vector3 middleHand = ClubHandOf(Vector3.Lerp(fromHips, toHips, HALF), middleTurn);
            Vector3 guardAxis = _trollPoseParts.GuardClub.normalized;
            Vector3 fromClub = fromTurn * guardAxis;
            Vector3 toClub = toTurn * guardAxis;
            Vector3 middleClub = middleTurn * guardAxis;
            Vector3 handArc = (middleHand - Vector3.Lerp(fromHand, toHand, HALF)) * ARC_MIDPOINT_SCALE;
            Vector3 fromTip = fromHand + fromClub * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 toTip = toHand + toClub * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 middleTip = middleHand + middleClub * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 tipArc = (middleTip - Vector3.Lerp(fromTip, toTip, HALF)) * ARC_MIDPOINT_SCALE;

            return _trollPoseParts.Club(fromHand, fromClub, toHand, toClub, handArc, tipArc);
        }
    }
}

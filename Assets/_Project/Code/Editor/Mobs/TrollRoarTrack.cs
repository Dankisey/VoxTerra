using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Рёв: набрал воздух, подался грудью вперёд и поводил открытой пастью по сторонам.</summary>
    /// <remarks>Дубина едет вместе с плечом, а обе стопы держат широкую опору. Точки заданы в обычном росте.</remarks>
    public static class TrollRoarTrack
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

        private static readonly Vector3 _windHips = new Vector3(0f, 0.46f, -0.12f);
        private static readonly Vector3 _roarHips = new Vector3(0f, 0.4f, 0.08f);
        private static readonly Vector3 _crouchDip = new Vector3(0f, -0.08f, 0f);
        private static readonly Vector3 _roarHeadShift = new Vector3(0f, 0f, 0.125f);
        private static readonly Vector3 _windHand = new Vector3(-1.05f, 1.1f, -0.45f);
        private static readonly Vector3 _roarHand = new Vector3(-1.15f, 1.05f, 0.7f);
        private static readonly Vector3 _leftBrace = new Vector3(-0.16f, 0f, 0.3f);
        private static readonly Vector3 _rightBrace = new Vector3(0.16f, 0f, -0.3f);
        private static readonly Vector3 _handArc = new Vector3(-0.08f, 0.1f, 0f);

        public static PoseTrack Create()
        {
            PoseProgress windBack = PoseProgress.From(PoseProgressSource.Phase)
                .WithRange(WIND_BACK_START_SHARE, 1f)
                .WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress bracing = PoseProgress.From(PoseProgressSource.Phase)
                .WithRange(0f, BRACE_END_SHARE)
                .WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress returning = PoseProgress.From(PoseProgressSource.Phase)
                .WithRange(RETURN_START_SHARE, 1f)
                .WithCurve(PoseProgressCurve.SmoothStep);

            PoseTrackPhase windup = PoseTrackPhase.Create(
                    "Windup",
                    TrollPoseParts.Paced(TrollPoseParts.Hips(TrollPoseParts.HipsRest, _windHips, 0f, WIND_LEAN), windBack)
                        .WithPointCycles(CrouchDip()),
                    TrollPoseParts.Paced(Head(0f, WIND_HEAD_LEAN, Vector3.zero, Vector3.zero), windBack),
                    TrollPoseParts.Paced(Jaw(0f, JAW_READY_DEGREES), windBack),
                    TrollPoseParts.Paced(Club(TrollPoseParts.HipsRest, 0f, _windHips, WIND_LEAN), windBack)
                        .WithPointCycles(CrouchDip()),
                    TrollPoseParts.FreeHand(TrollPoseParts.FreeHandRest, _windHand, _handArc),
                    TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _leftBrace), bracing),
                    TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.RightFoot, Vector3.zero, _rightBrace), bracing)
                )
                .WithEase(WIND_EASE);
            PoseTrackPhase active = PoseTrackPhase.Create(
                    "Active",
                    TrollPoseParts.Hips(_windHips, _roarHips, WIND_LEAN, ROAR_LEAN),
                    Head(WIND_HEAD_LEAN, ROAR_HEAD_LEAN, Vector3.zero, _roarHeadShift),
                    Jaw(JAW_READY_DEGREES, JAW_OPEN_DEGREES),
                    Club(_windHips, WIND_LEAN, _roarHips, ROAR_LEAN),
                    TrollPoseParts.FreeHand(_windHand, _roarHand, _handArc),
                    TrollPoseParts.Foot(PosePart.LeftFoot, _leftBrace, _leftBrace),
                    TrollPoseParts.Foot(PosePart.RightFoot, _rightBrace, _rightBrace)
                )
                .WithEase(STRIKE_EASE);
            PoseTrackPhase recovery = PoseTrackPhase.Create(
                "Recovery",
                TrollPoseParts.Paced(TrollPoseParts.Hips(_roarHips, TrollPoseParts.HipsRest, ROAR_LEAN, 0f), returning),
                TrollPoseParts.Paced(Head(ROAR_HEAD_LEAN, 0f, _roarHeadShift, Vector3.zero), returning)
                    .WithAngleCycles(PoseAngleCycle.Create(PoseAngleChannel.Twist, HEAD_SWING_DEGREES).WithPulse(RETURN_START_SHARE)),
                TrollPoseParts.Paced(Jaw(JAW_OPEN_DEGREES, 0f), returning),
                TrollPoseParts.Paced(Club(_roarHips, ROAR_LEAN, TrollPoseParts.HipsRest, 0f), returning),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(_roarHand, TrollPoseParts.FreeHandRest, _handArc), returning),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.LeftFoot, _leftBrace, Vector3.zero), returning),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.RightFoot, _rightBrace, Vector3.zero), returning)
            );
            PoseTrackPhase finish = PoseTrackPhase.Create(
                "Finish",
                TrollPoseParts.Hips(TrollPoseParts.HipsRest, TrollPoseParts.HipsRest, 0f, 0f),
                Head(0f, 0f, Vector3.zero, Vector3.zero),
                Jaw(0f, 0f),
                TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, Vector3.zero, Vector3.zero)
            );

            return PoseTrack.Create(windup, active, recovery, finish);
        }

        private static PosePartMotion Head(float fromLean, float toLean, Vector3 fromPoint, Vector3 toPoint)
        {
            return PosePartMotion.Between(PosePart.Head, PosePartKey.At(fromPoint).WithLean(fromLean), PosePartKey.At(toPoint).WithLean(toLean));
        }

        private static PosePartMotion Jaw(float fromDegrees, float toDegrees)
        {
            return PosePartMotion.Between(PosePart.Jaw, TrollPoseParts.Lean(fromDegrees), TrollPoseParts.Lean(toDegrees));
        }

        private static Vector3 ClubHandOf(Vector3 hips, Quaternion turn)
        {
            return hips + turn * (TrollPoseParts.GuardHand - TrollPoseParts.HipsRest);
        }

        /// <remarks>Присед предшествует откиду: низ повязки не проваливается в землю под наклонённым торсом.</remarks>
        private static PosePointCycle CrouchDip()
        {
            return PosePointCycle.Create(_crouchDip).WithNegativeAmplitude(Vector3.zero).WithPulse(CROUCH_PULSE_SHARE);
        }

        /// <summary>Кисть и кончик дубины идут дугами вращающегося плеча, а не срезают путь через корпус.</summary>
        private static PosePartMotion Club(Vector3 fromHips, float fromLean, Vector3 toHips, float toLean)
        {
            const float HALF = 0.5f;
            Quaternion fromTurn = Quaternion.AngleAxis(fromLean, Vector3.right);
            Quaternion toTurn = Quaternion.AngleAxis(toLean, Vector3.right);
            Quaternion middleTurn = Quaternion.AngleAxis(Mathf.Lerp(fromLean, toLean, HALF), Vector3.right);
            Vector3 fromHand = ClubHandOf(fromHips, fromTurn);
            Vector3 toHand = ClubHandOf(toHips, toTurn);
            Vector3 middleHand = ClubHandOf(Vector3.Lerp(fromHips, toHips, HALF), middleTurn);
            Vector3 guardAxis = TrollPoseParts.GuardClub.normalized;
            Vector3 fromClub = fromTurn * guardAxis;
            Vector3 toClub = toTurn * guardAxis;
            Vector3 middleClub = middleTurn * guardAxis;
            Vector3 handArc = (middleHand - Vector3.Lerp(fromHand, toHand, HALF)) * ARC_MIDPOINT_SCALE;
            Vector3 fromTip = fromHand + fromClub * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 toTip = toHand + toClub * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 middleTip = middleHand + middleClub * PoseTrackSampler.WEAPON_TIP_DISTANCE;
            Vector3 tipArc = (middleTip - Vector3.Lerp(fromTip, toTip, HALF)) * ARC_MIDPOINT_SCALE;

            return TrollPoseParts.Club(fromHand, fromClub, toHand, toClub, handArc, tipArc);
        }
    }
}

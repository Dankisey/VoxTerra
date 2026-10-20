using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовые дорожки броска гоблина и растерянности с пустой рукой.</summary>
    /// <remarks>
    /// Точки — как у <see cref="TrollPoseParts"/>. Дубина весь бросок лежит на правом плече, работает свободная левая рука.
    /// Кулак с дубиной задан в осях тела, а не корпуса, поэтому его ключи повёрнуты вокруг таза вместе с корпусом:
    /// неподвижный кулак при наклоне и скрутке оказывался внутри торса.
    /// Сервер держит гоблина ступнями в точке держания эффекта захвата, а показ вешает его на кисть: ниже на высоту шкирки
    /// и чуть впереди, чтобы кулак не закрывал морду (<c>CharacterCarriedPoseSettings</c>). Правишь одно — перемерь другое
    /// (<c>TrollPresentationTests.HeldGoblin_HangsFromTheHoldingHand_WhereTheServerHoldsIt</c>). Захват и подъём идут одной дугой: вниз к земле слева, к тику захвата кисть внизу,
    /// затем вверх над плечом за время подъёма тела.
    /// </remarks>
    public static class TrollThrowTracks
    {
        /// <summary>Кисть держит гоблина над левым плечом, чуть позади: тело гоблина снаружи корпуса.</summary>
        public static readonly Vector3 HoldingHand = new Vector3(-0.9f, 1.92f, -0.2f);

        /// <summary>Кисть у земли слева впереди — там, откуда сервер меряет досягаемость захвата.</summary>
        /// <remarks>Показ уводит кисть с этой точки к шкирке выбранного гоблина (слой <c>HandReach</c>).</remarks>
        public static readonly Vector3 GrabbingHand = new Vector3(-0.8f, 0.3f, 0.4f);

        /// <summary>Доля замаха, к которой кисть поднялась: захват на трети замаха и подъём тела после него.</summary>
        private const float LIFT_END_SHARE = 0.67f;
        private const float RELEASE_EASE = 0.5f;
        private const float RETURN_EASE = 0.7f;

        // Захват: присел и наклонился влево-вперёд к гоблину — импульс наклона и приседа посреди дуги кисти.
        private const float REACH_LEAN = 20f;
        private const float REACH_TWIST = -15f;
        private const float REACH_START_SHARE = 0.13f;
        private const float REACH_PULSE_SHARE = 1.2f;
        private static readonly Vector3 _reachCrouch = new Vector3(0f, -0.02f, 0.04f);

        // Упреждение броска: поднятый гоблин отведён, корпус откинут и скручен левым плечом назад;
        // бросок — скрутка левым плечом вперёд и наклон за рукой. Часть скрутки берёт таз.
        private const float WIND_LEAN = -10f;
        private const float WIND_TWIST = -20f;
        private const float WIND_HIPS_TWIST = -8f;
        private const float THROW_LEAN = 18f;
        private const float THROW_TWIST = 20f;
        private const float THROW_HIPS_TWIST = 8f;
        private const float HEAD_FOLLOW = 10f;
        private static readonly Vector3 _windHips = new Vector3(0f, 0.375f, -0.04f);
        private static readonly Vector3 _throwHips = new Vector3(0f, 0.36f, 0.06f);
        private static readonly Vector3 _releaseHand = new Vector3(-0.45f, 2f, 0.95f);
        private static readonly Vector3 _followHand = new Vector3(-0.2f, 0.85f, 1.05f);
        private static readonly Vector3 _liftArc = new Vector3(0.1f, -0.95f, 0.55f);
        private static readonly Vector3 _releaseArc = new Vector3(0f, 0.35f, 0.1f);
        private static readonly Vector3 _followArc = new Vector3(-0.1f, 0.1f, 0.35f);
        private static readonly Vector3 _returnArc = new Vector3(-0.35f, 0.1f, 0.3f);
        private static readonly Vector3 _strideFoot = new Vector3(0f, 0f, 0.15f);

        // Пустая рука: подносит кисть к глазам, разглядывает, растерянно оглядывается и опускает руку.
        private const float STARE_HEAD_LEAN = 25f;
        private const float PUZZLED_LOOK_DEGREES = 35f;
        private const float PUZZLED_LOOKS = 1.5f;
        private const float LOOK_AROUND_START_SHARE = 0.25f;
        private const float DROP_START_SHARE = 0.8f;
        private static readonly Vector3 _staringHand = new Vector3(-0.45f, 1.35f, 0.75f);
        private static readonly Vector3 _raiseToEyesArc = new Vector3(-0.3f, -0.1f, 0.35f);
        private static readonly Vector3 _dropArc = new Vector3(-0.2f, 0f, 0.15f);

        public static PoseTrack Throw()
        {
            PoseProgress grabAndLift = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, LIFT_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress windBack = PoseProgress.From(PoseProgressSource.Phase).WithRange(LIFT_END_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PosePartKey windHips = PosePartKey.At(_windHips).WithLean(WIND_LEAN).WithTwist(WIND_HIPS_TWIST);
            PosePartKey throwHips = PosePartKey.At(_throwHips).WithLean(THROW_LEAN).WithTwist(THROW_HIPS_TWIST);
            PosePartKey windTorso = Twisted(WIND_TWIST - WIND_HIPS_TWIST);
            PosePartKey throwTorso = Twisted(THROW_TWIST - THROW_HIPS_TWIST);
            Quaternion reachTurn = TurnOf(REACH_LEAN, 0f, REACH_TWIST);
            Quaternion windTurn = TurnOf(WIND_LEAN, WIND_HIPS_TWIST, WIND_TWIST - WIND_HIPS_TWIST);
            Quaternion throwTurn = TurnOf(THROW_LEAN, THROW_HIPS_TWIST, THROW_TWIST - THROW_HIPS_TWIST);
            Vector3 reachClubShift = CarriedHandOf(TrollPoseParts.HipsRest + _reachCrouch, reachTurn) - TrollPoseParts.GuardHand;
            Vector3 windHand = CarriedHandOf(_windHips, windTurn);
            Vector3 windClub = windTurn * TrollPoseParts.GuardClub;
            Vector3 throwHand = CarriedHandOf(_throwHips, throwTurn);
            Vector3 throwClub = throwTurn * TrollPoseParts.GuardClub;

            PoseTrackPhase windup = PoseTrackPhase.Create(
                "Windup",
                TrollPoseParts.Paced(TrollPoseParts.Hips(PosePartKey.At(TrollPoseParts.HipsRest), windHips), windBack)
                    .WithPointCycles(ReachDip(_reachCrouch))
                    .WithAngleCycles(ReachLean()),
                TrollPoseParts.Paced(TrollPoseParts.Torso(Twisted(0f), windTorso), windBack)
                    .WithAngleCycles(ReachTwist()),
                TrollPoseParts.Head(0f, 0f),
                TrollPoseParts.Paced(TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, windHand, windClub, Vector3.zero, Vector3.zero), windBack)
                    .WithPointCycles(ReachDip(reachClubShift)),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(TrollPoseParts.FreeHandRest, HoldingHand, _liftArc), grabAndLift)
            );
            PoseTrackPhase release = PoseTrackPhase.Create(
                    "Active",
                    TrollPoseParts.Hips(windHips, throwHips),
                    TrollPoseParts.Torso(windTorso, throwTorso),
                    TrollPoseParts.Head(0f, HEAD_FOLLOW),
                    TrollPoseParts.Club(windHand, windClub, throwHand, throwClub, Vector3.zero, Vector3.zero),
                    TrollPoseParts.FreeHand(HoldingHand, _releaseHand, _releaseArc),
                    TrollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _strideFoot).YieldingToWalking()
                )
                .WithEase(RELEASE_EASE);
            PoseTrackPhase follow = PoseTrackPhase.Create(
                    "Recovery",
                    TrollPoseParts.Hips(throwHips, PosePartKey.At(TrollPoseParts.HipsRest)),
                    TrollPoseParts.Torso(throwTorso, Twisted(0f)),
                    TrollPoseParts.Head(HEAD_FOLLOW, 0f),
                    TrollPoseParts.Club(throwHand, throwClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, Vector3.zero, Vector3.zero),
                    TrollPoseParts.FreeHand(_releaseHand, TrollPoseParts.FreeHandRest, _followArc + _returnArc),
                    TrollPoseParts.Foot(PosePart.LeftFoot, _strideFoot, Vector3.zero).YieldingToWalking()
                )
                .WithEase(RETURN_EASE);

            return PoseTrack.Create(windup, release, follow, Guard("Finish"));
        }

        /// <remarks>Начинается с кисти держания: в пустую руку тролль переходит из замаха, где рука уже поднята или поднимается.</remarks>
        public static PoseTrack EmptyHand()
        {
            PoseProgress drop = PoseProgress.From(PoseProgressSource.Phase).WithRange(DROP_START_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress lookUp = PoseProgress.From(PoseProgressSource.Phase).WithRange(LOOK_AROUND_START_SHARE, DROP_START_SHARE).WithCurve(PoseProgressCurve.SmoothStep);

            PoseTrackPhase raise = PoseTrackPhase.Create(
                "Windup",
                PosePartMotion.Between(PosePart.Hips, PosePartKey.At(TrollPoseParts.HipsRest), PosePartKey.At(TrollPoseParts.HipsRest)),
                TrollPoseParts.Head(0f, STARE_HEAD_LEAN),
                StillClub(),
                TrollPoseParts.FreeHand(HoldingHand, _staringHand, _raiseToEyesArc)
            );
            PoseTrackPhase stare = PoseTrackPhase.Create(
                "Active",
                PosePartMotion.Between(PosePart.Hips, PosePartKey.At(TrollPoseParts.HipsRest), PosePartKey.At(TrollPoseParts.HipsRest)),
                TrollPoseParts.Head(STARE_HEAD_LEAN, STARE_HEAD_LEAN),
                StillClub(),
                TrollPoseParts.FreeHand(_staringHand, _staringHand, Vector3.zero)
            );
            PoseTrackPhase puzzled = PoseTrackPhase.Create(
                "Recovery",
                PosePartMotion.Between(PosePart.Hips, PosePartKey.At(TrollPoseParts.HipsRest), PosePartKey.At(TrollPoseParts.HipsRest)),
                TrollPoseParts.Paced(TrollPoseParts.Head(STARE_HEAD_LEAN, 0f), lookUp)
                    .WithAngleCycles(PoseAngleCycle.Create(PoseAngleChannel.Twist, PUZZLED_LOOK_DEGREES).WithFrequency(PUZZLED_LOOKS)),
                StillClub(),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(_staringHand, TrollPoseParts.FreeHandRest, _dropArc), drop)
            );

            return PoseTrack.Create(raise, stare, puzzled, Guard("Finish"));
        }

        private static PosePartMotion StillClub()
        {
            return TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, Vector3.zero, Vector3.zero);
        }

        /// <summary>Поворот корпуса, как его ставит дорожка: таз курсом и наклоном, корпус от таза своей скруткой.</summary>
        private static Quaternion TurnOf(float hipsLean, float hipsTwist, float torsoTwist)
        {
            return Quaternion.AngleAxis(hipsTwist, Vector3.up) * Quaternion.AngleAxis(hipsLean, Vector3.right) * Quaternion.AngleAxis(torsoTwist, Vector3.up);
        }

        /// <summary>Где кулак с дубиной на плече, когда таз стоит в точке и корпус повёрнут.</summary>
        private static Vector3 CarriedHandOf(Vector3 hips, Quaternion turn)
        {
            return hips + turn * (TrollPoseParts.GuardHand - TrollPoseParts.HipsRest);
        }

        /// <summary>Сдвиг к гоблину — одна полуволна посреди дуги кисти: вниз к захвату и обратно к подъёму.</summary>
        /// <remarks>Таз так приседает, а кулак с дубиной едет за наклоном корпуса.</remarks>
        private static PosePointCycle ReachDip(Vector3 shift)
        {
            return PosePointCycle.Create(shift).WithNegativeAmplitude(Vector3.zero).WithPulse(REACH_PULSE_SHARE * LIFT_END_SHARE).WithOffset(-REACH_START_SHARE);
        }

        private static PoseAngleCycle ReachLean()
        {
            return PoseAngleCycle.Create(PoseAngleChannel.Lean, REACH_LEAN).WithNegativeAmplitude(0f).WithPulse(REACH_PULSE_SHARE * LIFT_END_SHARE).WithOffset(-REACH_START_SHARE);
        }

        private static PoseAngleCycle ReachTwist()
        {
            return PoseAngleCycle.Create(PoseAngleChannel.Twist, REACH_TWIST).WithNegativeAmplitude(0f).WithPulse(REACH_PULSE_SHARE * LIFT_END_SHARE).WithOffset(-REACH_START_SHARE);
        }

        private static PoseTrackPhase Guard(string name)
        {
            return PoseTrackPhase.Create(
                name,
                TrollPoseParts.Hips(PosePartKey.At(TrollPoseParts.HipsRest), PosePartKey.At(TrollPoseParts.HipsRest)),
                StillClub()
            );
        }

        private static PosePartKey Twisted(float degrees)
        {
            return PosePartKey.At(Vector3.zero).WithTwist(degrees);
        }
    }
}

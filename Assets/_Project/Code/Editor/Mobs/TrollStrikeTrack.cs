using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>
    /// Стартовая дорожка удара сверху: дубина медленно поднимается с плеча над голову, обрушивается перед собой
    /// и уходит концом в землю — тролль, согнувшись, дёргает её раз слабо и раз сильно и из второго рывка выдёргивает.
    /// </summary>
    /// <remarks>
    /// Точки в обычном росте и в осях тела от ступней: X вправо, Y вверх, Z вперёд; арматура тролля увеличивает их сама.
    /// Начало и конец — стойка с дубиной на плече из каталога моделей оружия. Тролль гнётся в тазу при прямой спине:
    /// цельный торс — жёсткий меш от таза до груди, и согнутый позвоночник уводил голову внутрь него.
    /// </remarks>
    public static class TrollStrikeTrack
    {
        /// <summary>Доля замаха, за которую дубина доходит до верха: остаток — фиксация курса, дубина замирает.</summary>
        private const float RAISE_END_SHARE = 0.8f;

        private const float ACTIVE_EASE = 0.6f;
        private const float FINISH_EASE = 0.7f;

        private const float LEAN_BACK = -10f;
        private const float BENT_LEAN = 50f;
        private const float TORSO_CURL = 6f;
        private const float HEAD_UP = -6f;
        private const float HEAD_FORWARD = -6f;

        // Рывки застрявшей дубины — импульсы на доле отхода: корпус и кулаки резко тянут назад и вверх.
        // Первый слабее, посреди отхода, с откатом; второй сильнее и кончается с отходом — из него дубину выдёргивают.
        private const float FIRST_TUG_START = 0.375f;
        private const float FIRST_TUG_SHARE = 0.25f;
        private const float FIRST_TUG_LEAN = 5f;
        private const float TUG_RETURN_SHARE = 0.3f;
        private const float LAST_TUG_SHARE = 0.3f;
        private const float LAST_TUG_LEAN = 10f;
        private const float HALF = 0.5f;
        private const float LAST_TUG_START = 1f - LAST_TUG_SHARE * HALF;
        private static readonly Vector3 _firstTugPull = new Vector3(0f, 0.03f, -0.06f);
        private static readonly Vector3 _firstTugHips = new Vector3(0f, 0f, -0.03f);
        private static readonly Vector3 _lastTugPull = new Vector3(0f, 0.07f, -0.14f);
        private static readonly Vector3 _lastTugHips = new Vector3(0f, 0f, -0.06f);

        private static readonly Vector3 _hipsRest = new Vector3(0f, 0.375f, 0f);
        private static readonly Vector3 _hipsBack = new Vector3(0f, 0.375f, -0.03f);
        private static readonly Vector3 _hipsBent = new Vector3(0f, 0.25f, -0.05f);

        private static readonly Vector3 _guardHand = new Vector3(0.55f, 1.3f, 0.55f);
        private static readonly Vector3 _guardClub = new Vector3(0.14f, 0.42f, -0.9f);
        private static readonly Vector3 _raisedHand = new Vector3(0.3f, 1.95f, 0f);
        private static readonly Vector3 _raisedClub = new Vector3(0f, 0.45f, -0.89f);
        private static readonly Vector3 _slammedHand = new Vector3(0.2f, 0.4f, 1.55f);
        private static readonly Vector3 _slammedClub = new Vector3(0f, -0.48f, 0.88f);

        // К рукояти вторую кисть ведёт хват (время подхода — в позе удара), а с рукояти она уходит своей дугой:
        // мгновенный уход — прыжок кулака через всё тело. Точки — где хват держит её на застрявшей дубине и где она висит.
        private static readonly Vector3 _freeHandRest = new Vector3(-0.85f, 0.56f, 0f);
        private static readonly Vector3 _freeHandOnSlammedClub = new Vector3(0.2f, 0.544f, 1.287f);
        private static readonly Vector3 _freeHandLetGoArc = new Vector3(-0.65f, 0.2f, 0.6f);

        // Дуги проводят кулак и конец дубины над головой, а не сквозь тело.
        private static readonly Vector3 _raiseHandArc = new Vector3(0f, 0.2f, 0.1f);
        private static readonly Vector3 _raiseTipArc = new Vector3(0f, 0.6f, 0f);
        private static readonly Vector3 _slamHandArc = new Vector3(0f, 0.55f, 0.6f);
        private static readonly Vector3 _slamTipArc = new Vector3(0f, 1.9f, 0.35f);
        private static readonly Vector3 _yankHandArc = new Vector3(0.1f, 0.3f, 0.1f);
        private static readonly Vector3 _yankTipArc = new Vector3(0.1f, 1.5f, 0f);

        public static PoseTrack Create()
        {
            return PoseTrack.Create(Windup(), Active(), Recovery(), Finish());
        }

        private static PoseTrackPhase Windup()
        {
            PoseProgress raise = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, RAISE_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);

            return PoseTrackPhase.Create(
                "Windup",
                Paced(Hips(_hipsRest, _hipsBack, 0f, LEAN_BACK), raise),
                Paced(Torso(0f, 0f), raise),
                Paced(Head(0f, HEAD_UP), raise),
                Paced(Club(_guardHand, _guardClub, _raisedHand, _raisedClub, _raiseHandArc, _raiseTipArc), raise)
            );
        }

        private static PoseTrackPhase Active()
        {
            return PoseTrackPhase.Create(
                    "Active",
                    Hips(_hipsBack, _hipsBent, LEAN_BACK, BENT_LEAN),
                    Torso(0f, TORSO_CURL),
                    Head(HEAD_UP, HEAD_FORWARD),
                    Club(_raisedHand, _raisedClub, _slammedHand, _slammedClub, _slamHandArc, _slamTipArc)
                )
                .WithEase(ACTIVE_EASE);
        }

        /// <remarks>Поза стоит, двигаются только рывки: дубина концом в земле, обе руки на ней.</remarks>
        private static PoseTrackPhase Recovery()
        {
            return PoseTrackPhase.Create(
                "Recovery",
                Hips(_hipsBent, _hipsBent, BENT_LEAN, BENT_LEAN)
                    .WithPointCycles(FirstTug(_firstTugHips), LastTug(_lastTugHips))
                    .WithAngleCycles(FirstTugLean(), LastTugLean()),
                Torso(TORSO_CURL, TORSO_CURL),
                Head(HEAD_FORWARD, HEAD_FORWARD),
                Club(_slammedHand, _slammedClub, _slammedHand, _slammedClub, Vector3.zero, Vector3.zero)
                    .WithPointCycles(FirstTug(_firstTugPull), LastTug(_lastTugPull))
            );
        }

        private static PoseTrackPhase Finish()
        {
            return PoseTrackPhase.Create(
                    "Finish",
                    Hips(_hipsBent, _hipsRest, BENT_LEAN, 0f),
                    Torso(TORSO_CURL, 0f),
                    Head(HEAD_FORWARD, 0f),
                    Club(_slammedHand, _slammedClub, _guardHand, _guardClub, _yankHandArc, _yankTipArc),
                    FreeHand(_freeHandOnSlammedClub, _freeHandRest, _freeHandLetGoArc)
                )
                .WithEase(FINISH_EASE);
        }

        /// <summary>Слабый рывок посреди отхода и откат мельче него.</summary>
        private static PosePointCycle FirstTug(Vector3 pull)
        {
            return PosePointCycle.Create(pull)
                .WithNegativeAmplitude(pull * TUG_RETURN_SHARE)
                .WithPulse(FIRST_TUG_SHARE)
                .WithOffset(-FIRST_TUG_START);
        }

        private static PoseAngleCycle FirstTugLean()
        {
            return PoseAngleCycle.Create(PoseAngleChannel.Lean, -FIRST_TUG_LEAN)
                .WithNegativeAmplitude(-FIRST_TUG_LEAN * TUG_RETURN_SHARE)
                .WithPulse(FIRST_TUG_SHARE)
                .WithOffset(-FIRST_TUG_START);
        }

        /// <summary>Сильный рывок без отката: его полуволна кончается с отходом, и дубину сразу выдёргивают.</summary>
        /// <remarks>
        /// Откат обнулён: импульс заходит за конец отхода, и его вторая половина, перенесённая циклом
        /// в начало отхода, качнула бы тролля, едва дубина вошла в землю.
        /// </remarks>
        private static PosePointCycle LastTug(Vector3 pull)
        {
            return PosePointCycle.Create(pull)
                .WithNegativeAmplitude(Vector3.zero)
                .WithPulse(LAST_TUG_SHARE)
                .WithOffset(-LAST_TUG_START);
        }

        private static PoseAngleCycle LastTugLean()
        {
            return PoseAngleCycle.Create(PoseAngleChannel.Lean, -LAST_TUG_LEAN)
                .WithNegativeAmplitude(0f)
                .WithPulse(LAST_TUG_SHARE)
                .WithOffset(-LAST_TUG_START);
        }

        private static PosePartMotion Paced(PosePartMotion motion, PoseProgress progress)
        {
            return motion.WithPointProgress(progress).WithAngleProgress(progress);
        }

        private static PosePartMotion Hips(Vector3 from, Vector3 to, float fromLean, float toLean)
        {
            return PosePartMotion.Between(PosePart.Hips, PosePartKey.At(from).WithLean(fromLean), PosePartKey.At(to).WithLean(toLean));
        }

        private static PosePartMotion Torso(float fromLean, float toLean)
        {
            return PosePartMotion.Between(
                PosePart.Torso,
                PosePartKey.At(Vector3.zero).WithLean(fromLean),
                PosePartKey.At(Vector3.zero).WithLean(toLean)
            );
        }

        private static PosePartMotion Head(float fromLean, float toLean)
        {
            return PosePartMotion.Between(
                    PosePart.Head,
                    PosePartKey.At(Vector3.zero).WithLean(fromLean),
                    PosePartKey.At(Vector3.zero).WithLean(toLean)
                )
                .WithSpace(PoseSpace.Look);
        }

        private static PosePartMotion FreeHand(Vector3 from, Vector3 to, Vector3 arc)
        {
            return PosePartMotion.Between(PosePart.FreeHand, PosePartKey.At(from), PosePartKey.At(to)).WithArc(arc);
        }

        private static PosePartMotion Club(Vector3 fromHand, Vector3 fromClub, Vector3 toHand, Vector3 toClub, Vector3 handArc, Vector3 tipArc)
        {
            return PosePartMotion.Between(
                    PosePart.WeaponHand,
                    PosePartKey.At(fromHand).WithWeapon(fromClub.normalized, 0f),
                    PosePartKey.At(toHand).WithWeapon(toClub.normalized, 0f)
                )
                .WithArc(handArc)
                .WithTipArc(tipArc);
        }
    }
}

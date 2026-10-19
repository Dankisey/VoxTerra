using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    /// <summary>Стартовые дорожки тролля: ближний набор (размах, плюх пузом, торнадо с торможением на одной ноге) и посадка оглушённого.</summary>
    /// <remarks>
    /// Точки — как у <see cref="TrollPoseParts"/>. Фазы дорожки идут за фазами действия: замах, удар, отход, фиксация.
    /// Вращение торнадо — курс тела на сервере, дорожка держит только раскинутые руки.
    /// </remarks>
    public static class TrollMoveTracks
    {
        private const float WIND_END_SHARE = 0.8f;
        private const float SEAT_EASE = 1f;
        private const float SWING_EASE = 0.6f;
        private const float RETURN_EASE = 0.7f;
        private const float HALF_WAVE = 0.5f;

        // Посадка оглушённого: сильно откинулся назад на повязку, ноги вперёд, левой рукой опёрся о землю за спиной,
        // голова запрокинута дальше корпуса — не держится прямо и не уходит в живот. Правая кисть с дубиной лежит у земли.
        private const float SEAT_LEAN = -60f;
        private const float SEAT_HEAD_LEAN = -70f;
        private const float SEAT_TORSO_HEIGHT_SHARE = 0.9f;
        private static readonly Vector3 _seatHips = new Vector3(0f, 0.5f, -0.05f);
        private static readonly Vector3 _seatLeftHand = new Vector3(-0.85f, 0.16f, -0.6f);
        private static readonly Vector3 _seatRightHand = new Vector3(0.85f, 0.125f, -0.2f);
        private static readonly Vector3 _seatFoot = new Vector3(0f, 0f, 0.55f);

        /// <summary>Выроненная дубина лежит перед телом, чуть наружу, и концом касается земли.</summary>
        private static readonly Vector3 _seatClub = new Vector3(0.42f, -0.18f, 0.9f);

        // Размах: стойка бейсболиста — обе кисти у правого плеча, дубина торчит вверх-назад, корпус скручен за ней,
        // вес на задней ноге, передняя чуть приподнята. Удар — наискось через весь объём: сверху справа вниз налево,
        // к концу кончик у самой земли; передняя нога шагает вперёд, тяжёлая дубина утягивает корпус дальше удара,
        // и задняя пятка отрывается. Замах торнадо от неё отличается: одна рука, дубина висит вниз.
        // Скрутка — поворот плеч; большую её часть берёт таз, а с ним цельный торс: скрутка корпуса крутит лишь
        // позвоночник и грудь, и без таза тело стояло прямо, пока ездили одни плечи.
        private const float SWEEP_WIND_TWIST = 30f;
        private const float SWEEP_FOLLOW_TWIST = -55f;
        private const float SWEEP_WIND_HIPS_TWIST = 20f;
        private const float SWEEP_FOLLOW_HIPS_TWIST = -40f;
        private const float SWEEP_LEAN = 14f;
        private const float SWEEP_HEEL_LIFT = 25f;
        private static readonly Vector3 _sweepLoadFoot = new Vector3(0f, 0.12f, -0.05f);
        private static readonly Vector3 _sweepStrideFoot = new Vector3(-0.05f, 0f, 0.2f);
        private static readonly Vector3 _sweepPivotFoot = new Vector3(0f, 0.1f, 0f);
        private static readonly Vector3 _sweepWindHand = new Vector3(0.9f, 1.85f, 0f);
        private static readonly Vector3 _sweepWindClub = new Vector3(0.2f, 0.75f, -0.6f);
        private static readonly Vector3 _sweepFollowHand = new Vector3(-0.7f, 0.5f, 0.85f);
        private static readonly Vector3 _sweepFollowClub = new Vector3(-0.9f, -0.25f, 0.4f);
        private static readonly Vector3 _sweepWindArc = new Vector3(0.4f, 0.3f, 0f);
        private static readonly Vector3 _sweepHandArc = new Vector3(0f, 0.15f, 1.1f);
        private static readonly Vector3 _sweepTipArc = new Vector3(0f, 0f, 2.2f);
        private static readonly Vector3 _sweepReturnArc = new Vector3(0.1f, 0.3f, 0.4f);
        private static readonly Vector3 _sweepReturnTipArc = new Vector3(0f, 1.4f, 0f);

        // Плюх: до отрыва присел, наклонившись, вскинул дубину выше и отвёл свободную руку назад (упреждение; кулак с
        // дубиной перед грудью назад не уходит — там корпус), в полёте выбросил руки вперёд
        // над головой и повернулся пузом вниз — к касанию уже лежит; удар — дубина обрушивается на землю.
        // Лёжа голова продолжает линию корпуса и смотрит вперёд-вниз, стопы повёрнуты вместе с телом носком вниз.
        // К концу отхода кулаки упираются в землю под грудью; в фиксации тролль медленно отжимается и рывком встаёт
        // на ноги — стопы поворачиваются под тело вместе с ним. Сам прыжок — движение тела на сервере.
        private const float FLOP_LEAN = 80f;
        private const float FLOP_HEAD_LEAN = 55f;
        private const float FLOP_FEET_LEAN = 70f;
        private const float FLOP_GATHER_SHARE = 0.75f;
        private const float FLOP_PUSH_SHARE = 0.55f;
        private const float FLOP_FEET_SWING_SHARE = 0.45f;
        private const float FLOP_RISE_EASE = 2.2f;
        private const float FLOP_UPRIGHT_SHARE = 0.85f;
        private const float FLOP_CROUCH_LEAN = 10f;
        private const float FLOP_TURN_DELAY_SHARE = 0.1f;
        private static readonly Vector3 _flopCrouch = new Vector3(0f, -0.1f, 0f);
        private static readonly Vector3 _flopClubRaise = new Vector3(0.15f, 0.5f, 0.3f);
        private static readonly Vector3 _flopFreeArmBack = new Vector3(0f, 0.5f, -0.7f);
        private static readonly Vector3 _flopFlightHand = new Vector3(0.85f, 1.75f, 1.2f);
        private static readonly Vector3 _flopFlightArc = new Vector3(0.35f, 0.25f, 0f);
        private static readonly Vector3 _flopFlightClub = new Vector3(0.1f, 0.8f, -0.6f);
        private static readonly Vector3 _flopFlightFreeHand = new Vector3(-0.85f, 1.7f, 1.2f);
        private static readonly Vector3 _flopSlamTipArc = new Vector3(0f, 1.2f, 1.2f);
        private static readonly Vector3 _flopHips = new Vector3(0f, 0.5f, 0.55f);
        private static readonly Vector3 _flopFeet = new Vector3(0f, 0.12f, -0.4f);
        private static readonly Vector3 _flopPushHand = new Vector3(0.8f, 0.16f, 1.35f);
        private static readonly Vector3 _flopPushClub = new Vector3(0.5f, 0f, 0.85f);
        private static readonly Vector3 _flopPushFreeHand = new Vector3(-0.8f, 0.16f, 1.3f);
        private static readonly Vector3 _flopHand = new Vector3(0.95f, 0.25f, 1.3f);
        private static readonly Vector3 _flopClub = new Vector3(0.55f, -0.05f, 0.85f);
        private static readonly Vector3 _flopFreeHand = new Vector3(-0.95f, 0.25f, 1.2f);
        private static readonly Vector3 _flopRiseClubArc = new Vector3(0.5f, 0.4f, 0.3f);
        private static readonly Vector3 _flopRiseFreeArc = new Vector3(-0.5f, 0.4f, 0f);

        // Торнадо крутится против часовой стрелки, вслед за дубиной (справа налево). Замах — упреждение: корпус
        // закручен вправо, против будущего вращения, тело чуть присело, дубина в одной руке справа сзади висит
        // наискось вниз, концом почти у земли: видно, как она тяжела. Скрутка — поворот плеч, часть её берёт таз.
        private const float TORNADO_WIND_TWIST = 50f;
        private const float TORNADO_WIND_HIPS_TWIST = 30f;
        private const float TORNADO_WIND_LEAN = 8f;
        private static readonly Vector3 _tornadoWindHips = new Vector3(0f, 0.33f, 0f);
        private static readonly Vector3 _tornadoWindHand = new Vector3(1.0f, 0.95f, -0.1f);
        private static readonly Vector3 _tornadoWindClub = new Vector3(0.15f, -0.37f, -0.92f);
        private static readonly Vector3 _tornadoWindArc = new Vector3(0.6f, 0.1f, 0f);
        private static readonly Vector3 _tornadoWindFreeHand = new Vector3(-0.9f, 1.1f, 0.5f);

        // Раскрутка: двумя руками, дубина вынесена вбок на вытянутых руках, корпус откинут назад от её тяжести.
        private const float TORNADO_SPIN_LEAN = -15f;
        private const float SHORT_SPIN_ENTRY_SHARE = 0.15f;
        private const float LONG_SPIN_ENTRY_SHARE = 0.075f;
        private const float SPIN_BOBS = 4f;
        private static readonly Vector3 _spinBob = new Vector3(0f, 0.03f, 0f);
        private static readonly Vector3 _spinHand = new Vector3(1.3f, 1.15f, 0.6f);
        private static readonly Vector3 _spinClub = new Vector3(1f, 0.1f, 0.2f);

        // Торможение — «ласточка»: стоит на левой ноге под центром масс (тело наклонено вперёд — и опора впереди),
        // правая отведена назад в противовес, руки раскинуты. Пять прыжков: присед-удар на приземлении — он же
        // упреждение следующего толчка, вверху короткое зависание; вращение гаснет постепенно (сервер).
        private const float BRAKE_SETTLE_SHARE = 0.2f;
        private const float BRAKE_LEAN = 70f;
        private const float BRAKE_HEAD_UP = -25f;
        private const float BRAKE_HOPS = 5f;
        private const float BRAKE_HOP_SHARE = 0.9f;
        private const float BRAKE_LANDING_LEAN = 5f;
        private static readonly Vector3 _brakeHips = new Vector3(0.05f, 0.54f, 0.05f);
        private static readonly Vector3 _brakeHop = new Vector3(0f, 0.17f, 0f);
        private static readonly Vector3 _brakeLanding = new Vector3(0f, 0.06f, 0f);
        private static readonly Vector3 _brakeFootHop = new Vector3(0f, 0.12f, 0f);
        private static readonly Vector3 _brakeStandFoot = new Vector3(0.05f, 0f, 0.35f);
        private static readonly Vector3 _brakeRaisedFoot = new Vector3(0f, 0.65f, -0.85f);
        private static readonly Vector3 _brakeHand = new Vector3(1f, 0.85f, 0.85f);
        private static readonly Vector3 _brakeClub = new Vector3(1f, 0f, 0.2f);
        private static readonly Vector3 _brakeFreeHand = new Vector3(-1f, 0.85f, 0.85f);
        private static readonly Vector3 _brakeReturnArc = new Vector3(0.3f, 0.1f, 0.2f);
        private static readonly Vector3 _spinToBrakeFreeArc = new Vector3(0f, 0.5f, 1.4f);

        /// <summary>Где вторая кисть держала рукоять на раскрутке: отсюда она уходит в сторону, отпуская дубину.</summary>
        private static readonly Vector3 _spinGripHand = new Vector3(1.0f, 1.12f, 0.55f);

        /// <summary>Посадка оглушённого — та же, что у игрока и гоблина, но под тело без ног.</summary>
        /// <remarks>
        /// Пятая точка тролля — край повязки ниже таза, поэтому таз стоит высоко, а голову опускает откид корпуса.
        /// Левая кисть упирается в землю за спиной; правая держит дубину и тянется не дальше руки, иначе дубина уходит в землю.
        /// </remarks>
        public static PoseTrack StaggerSeat()
        {
            PoseTrackPhase seated = PoseTrackPhase.Create(
                    "Seated",
                    PosePartMotion.Still(PosePart.Hips, PosePartKey.At(_seatHips).WithLean(SEAT_LEAN)),
                    PosePartMotion.Still(PosePart.Torso, PosePartKey.At(Vector3.zero).WithHeightShare(SEAT_TORSO_HEIGHT_SHARE)),
                    PosePartMotion.Still(PosePart.Head, PosePartKey.At(Vector3.zero).WithLean(SEAT_HEAD_LEAN)),
                    PosePartMotion.Still(PosePart.FreeHand, PosePartKey.At(_seatLeftHand)).WithSpace(PoseSpace.Ground),
                    PosePartMotion.Still(PosePart.WeaponHand, PosePartKey.At(_seatRightHand).WithWeapon(_seatClub.normalized, 0f)).WithSpace(PoseSpace.Ground).WithReachLimit(),
                    PosePartMotion.Still(PosePart.LeftFoot, PosePartKey.At(_seatFoot)).WithSpace(PoseSpace.StanceFoot).WithReachLimit(),
                    PosePartMotion.Still(PosePart.RightFoot, PosePartKey.At(_seatFoot)).WithSpace(PoseSpace.StanceFoot).WithReachLimit()
                )
                .WithEase(SEAT_EASE);

            return PoseTrack.Create(seated);
        }

        public static PoseTrack Sweep()
        {
            PoseProgress wind = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, WIND_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            Vector3 rest = TrollPoseParts.HipsRest;

            PosePartKey windHips = PosePartKey.At(rest).WithTwist(SWEEP_WIND_HIPS_TWIST);
            PosePartKey followHips = PosePartKey.At(rest).WithLean(SWEEP_LEAN).WithTwist(SWEEP_FOLLOW_HIPS_TWIST);
            PosePartKey windTorso = Twisted(SWEEP_WIND_TWIST - SWEEP_WIND_HIPS_TWIST);
            PosePartKey followTorso = Twisted(SWEEP_FOLLOW_TWIST - SWEEP_FOLLOW_HIPS_TWIST);

            PoseTrackPhase windup = PoseTrackPhase.Create(
                "Windup",
                TrollPoseParts.Paced(TrollPoseParts.Hips(PosePartKey.At(rest), windHips), wind),
                TrollPoseParts.Paced(TrollPoseParts.Torso(TrollPoseParts.Lean(0f), windTorso), wind),
                TrollPoseParts.Paced(TrollPoseParts.Head(0f, 0f), wind),
                TrollPoseParts.Paced(TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, _sweepWindHand, _sweepWindClub, _sweepWindArc, Vector3.zero), wind),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _sweepLoadFoot), wind).YieldingToWalking()
            );
            PoseTrackPhase active = PoseTrackPhase.Create(
                    "Active",
                    TrollPoseParts.Hips(windHips, followHips),
                    TrollPoseParts.Torso(windTorso, followTorso),
                    TrollPoseParts.Head(0f, 0f),
                    TrollPoseParts.Club(_sweepWindHand, _sweepWindClub, _sweepFollowHand, _sweepFollowClub, _sweepHandArc, _sweepTipArc),
                    TrollPoseParts.Foot(PosePart.LeftFoot, _sweepLoadFoot, _sweepStrideFoot).YieldingToWalking(),
                    TrollPoseParts.Foot(PosePart.RightFoot, PosePartKey.At(Vector3.zero), SweepPivotFoot()).YieldingToWalking()
                )
                .WithEase(SWING_EASE);
            PoseTrackPhase recovery = PoseTrackPhase.Create(
                    "Recovery",
                    TrollPoseParts.Hips(followHips, PosePartKey.At(rest)),
                    TrollPoseParts.Torso(followTorso, TrollPoseParts.Lean(0f)),
                    TrollPoseParts.Head(0f, 0f),
                    TrollPoseParts.Club(_sweepFollowHand, _sweepFollowClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, _sweepReturnArc, _sweepReturnTipArc),
                    TrollPoseParts.Foot(PosePart.LeftFoot, _sweepStrideFoot, Vector3.zero).YieldingToWalking(),
                    TrollPoseParts.Foot(PosePart.RightFoot, SweepPivotFoot(), PosePartKey.At(Vector3.zero)).YieldingToWalking()
                )
                .WithEase(RETURN_EASE);

            return PoseTrack.Create(windup, active, recovery, Guard("Finish"));
        }

        /// <param name="launchShare">Доля замаха, в которую тело отрывается от земли (<see cref="ActionLeap.LaunchTickOf"/>).</param>
        public static PoseTrack BellyFlop(float launchShare)
        {
            Vector3 rest = TrollPoseParts.HipsRest;

            // До отрыва — одна полуволна приседа; с отрыва руки идут вперёд, а корпус поворачивается в лежачее чуть
            // позже — когда кулак уже ушёл от груди.
            float crouchFrequency = HALF_WAVE / launchShare;
            PoseProgress flight = PoseProgress.From(PoseProgressSource.Phase).WithRange(launchShare, 1f).WithCurve(PoseProgressCurve.Linear);
            PoseProgress turn = PoseProgress.From(PoseProgressSource.Phase).WithRange(launchShare + FLOP_TURN_DELAY_SHARE, 1f).WithCurve(PoseProgressCurve.Linear);
            PoseAngleCycle crouchLean = PoseAngleCycle.Create(PoseAngleChannel.Lean, FLOP_CROUCH_LEAN).WithNegativeAmplitude(0f).WithFrequency(crouchFrequency);
            PoseTrackPhase windup = PoseTrackPhase.Create(
                "Windup",
                TrollPoseParts.Paced(TrollPoseParts.Hips(rest, _flopHips, 0f, FLOP_LEAN), turn)
                    .WithPointCycles(Crouch(_flopCrouch, crouchFrequency))
                    .WithAngleCycles(crouchLean),
                TrollPoseParts.Torso(TrollPoseParts.Lean(0f), TrollPoseParts.Lean(0f)),
                TrollPoseParts.Paced(TrollPoseParts.Head(0f, FLOP_HEAD_LEAN), flight),
                TrollPoseParts.Paced(TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, _flopFlightHand, _flopFlightClub, _flopFlightArc, Vector3.zero), flight)
                    .WithPointCycles(Crouch(_flopClubRaise, crouchFrequency)),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(TrollPoseParts.FreeHandRest, _flopFlightFreeHand, Vector3.zero), flight)
                    .WithPointCycles(Crouch(_flopFreeArmBack, crouchFrequency)),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.LeftFoot, PosePartKey.At(Vector3.zero), LyingFoot()), flight),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.RightFoot, PosePartKey.At(Vector3.zero), LyingFoot()), flight)
            );
            PoseTrackPhase active = PoseTrackPhase.Create(
                "Active",
                TrollPoseParts.Hips(_flopHips, _flopHips, FLOP_LEAN, FLOP_LEAN),
                TrollPoseParts.Torso(TrollPoseParts.Lean(0f), TrollPoseParts.Lean(0f)),
                TrollPoseParts.Head(FLOP_HEAD_LEAN, FLOP_HEAD_LEAN),
                TrollPoseParts.Club(_flopFlightHand, _flopFlightClub, _flopHand, _flopClub, Vector3.zero, _flopSlamTipArc),
                TrollPoseParts.FreeHand(_flopFlightFreeHand, _flopFreeHand, Vector3.zero),
                TrollPoseParts.Foot(PosePart.LeftFoot, LyingFoot(), LyingFoot()),
                TrollPoseParts.Foot(PosePart.RightFoot, LyingFoot(), LyingFoot())
            );
            PoseProgress gather = PoseProgress.From(PoseProgressSource.Phase).WithRange(FLOP_GATHER_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseTrackPhase lying = PoseTrackPhase.Create(
                "Recovery",
                TrollPoseParts.Hips(_flopHips, _flopHips, FLOP_LEAN, FLOP_LEAN),
                TrollPoseParts.Torso(TrollPoseParts.Lean(0f), TrollPoseParts.Lean(0f)),
                TrollPoseParts.Head(FLOP_HEAD_LEAN, FLOP_HEAD_LEAN),
                TrollPoseParts.Paced(TrollPoseParts.Club(_flopHand, _flopClub, _flopPushHand, _flopPushClub, Vector3.zero, Vector3.zero), gather),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(_flopFreeHand, _flopPushFreeHand, Vector3.zero), gather),
                TrollPoseParts.Foot(PosePart.LeftFoot, LyingFoot(), LyingFoot()),
                TrollPoseParts.Foot(PosePart.RightFoot, LyingFoot(), LyingFoot())
            );

            // Встаёт в фиксации: коробка лежачего — только на отход, пока голова у земли. Таз идёт степенной
            // кривой — долгий упор и быстрый рывок — и выпрямляется чуть раньше конца, чтобы кулак, вернувшись
            // к груди, не попал в ещё наклонённый корпус; кулаки держат землю до рывка, стопы разворачиваются под тело.
            PoseProgress pushOff = PoseProgress.From(PoseProgressSource.Phase).WithRange(FLOP_PUSH_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress feetUnder = PoseProgress.From(PoseProgressSource.Phase).WithRange(FLOP_FEET_SWING_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress standUp = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, FLOP_UPRIGHT_SHARE);
            PoseTrackPhase rising = PoseTrackPhase.Create(
                    "Finish",
                    TrollPoseParts.Paced(TrollPoseParts.Hips(_flopHips, rest, FLOP_LEAN, 0f), standUp),
                    TrollPoseParts.Torso(TrollPoseParts.Lean(0f), TrollPoseParts.Lean(0f)),
                    TrollPoseParts.Paced(TrollPoseParts.Head(FLOP_HEAD_LEAN, 0f), standUp),
                    TrollPoseParts.Paced(TrollPoseParts.Club(_flopPushHand, _flopPushClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, _flopRiseClubArc, Vector3.zero), pushOff),
                    TrollPoseParts.Paced(TrollPoseParts.FreeHand(_flopPushFreeHand, TrollPoseParts.FreeHandRest, _flopRiseFreeArc), pushOff),
                    TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.LeftFoot, LyingFoot(), PosePartKey.At(Vector3.zero)), feetUnder),
                    TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.RightFoot, LyingFoot(), PosePartKey.At(Vector3.zero)), feetUnder)
                )
                .WithEase(FLOP_RISE_EASE);

            return PoseTrack.Create(windup, active, lying, rising);
        }

        /// <param name="brakesOnOneLeg">Короткое торнадо тормозит «ласточкой»; длинное падает в оглушение, и его отход — миг.</param>
        /// <remarks>Хват по фазам задаёт поза удара: одной рукой всё, кроме раскрутки (<see cref="TornadoOneHandedPhases"/>).</remarks>
        public static PoseTrack Tornado(bool brakesOnOneLeg)
        {
            PoseProgress wind = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, WIND_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            Vector3 rest = TrollPoseParts.HipsRest;
            PosePartKey windHips = PosePartKey.At(_tornadoWindHips).WithLean(TORNADO_WIND_LEAN).WithTwist(TORNADO_WIND_HIPS_TWIST);
            PosePartKey windTorso = Twisted(TORNADO_WIND_TWIST - TORNADO_WIND_HIPS_TWIST);

            PoseTrackPhase windup = PoseTrackPhase.Create(
                "Windup",
                TrollPoseParts.Paced(TrollPoseParts.Hips(PosePartKey.At(rest), windHips), wind),
                TrollPoseParts.Paced(TrollPoseParts.Torso(TrollPoseParts.Lean(0f), windTorso), wind),
                TrollPoseParts.Paced(TrollPoseParts.Head(0f, 0f), wind),
                TrollPoseParts.Paced(TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, _tornadoWindHand, _tornadoWindClub, _tornadoWindArc, Vector3.zero), wind),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(TrollPoseParts.FreeHandRest, _tornadoWindFreeHand, Vector3.zero), wind)
            );

            // Срыв во вращение резкий — за начало фазы, дальше тело держит позу вращения. Вторую кисть ведёт хват:
            // в раскрутке поза её не ставит.
            // Длинное торнадо крутится вдвое дольше: доля входа вдвое меньше, по времени вход тот же.
            float entryShare = brakesOnOneLeg ? SHORT_SPIN_ENTRY_SHARE : LONG_SPIN_ENTRY_SHARE;
            PoseProgress breakIntoSpin = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, entryShare).WithCurve(PoseProgressCurve.SmoothStep);
            PoseTrackPhase active = PoseTrackPhase.Create(
                "Active",
                TrollPoseParts.Paced(TrollPoseParts.Hips(windHips, PosePartKey.At(rest).WithLean(TORNADO_SPIN_LEAN)), breakIntoSpin)
                    .WithPointCycles(PosePointCycle.Create(_spinBob).WithFrequency(SPIN_BOBS)),
                TrollPoseParts.Paced(TrollPoseParts.Torso(windTorso, TrollPoseParts.Lean(0f)), breakIntoSpin),
                TrollPoseParts.Head(0f, 0f),
                TrollPoseParts.Paced(TrollPoseParts.Club(_tornadoWindHand, _tornadoWindClub, _spinHand, _spinClub, Vector3.zero, Vector3.zero), breakIntoSpin)
            );

            if (brakesOnOneLeg == false)
                return PoseTrack.Create(windup, active, Spin("Recovery"), Spin("Finish"));

            return PoseTrack.Create(windup, active, Brake(), BrakeEnd());
        }

        /// <summary>Фазы торнадо, в которых дубину держит одна рука: всё, кроме раскрутки.</summary>
        public static CombatActionPhaseMask TornadoOneHandedPhases =>
            CombatActionPhaseMask.Windup | CombatActionPhaseMask.Recovery | CombatActionPhaseMask.Finish;

        /// <summary>Встаёт на левую ногу «ласточкой» за первую долю отхода и прыгает на ней, гася кручение.</summary>
        private static PoseTrackPhase Brake()
        {
            PoseProgress settle = PoseProgress.From(PoseProgressSource.Phase).WithRange(0f, BRAKE_SETTLE_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            PosePointCycle hipsHop = PosePointCycle.Create(_brakeHop).WithNegativeAmplitude(_brakeLanding).WithPulse(BRAKE_HOP_SHARE).WithFrequency(BRAKE_HOPS);
            PosePointCycle footHop = PosePointCycle.Create(_brakeFootHop).WithNegativeAmplitude(Vector3.zero).WithPulse(BRAKE_HOP_SHARE).WithFrequency(BRAKE_HOPS);
            PoseAngleCycle landingLean = PoseAngleCycle.Create(PoseAngleChannel.Lean, 0f).WithNegativeAmplitude(-BRAKE_LANDING_LEAN).WithPulse(BRAKE_HOP_SHARE).WithFrequency(BRAKE_HOPS);

            return PoseTrackPhase.Create(
                "Recovery",
                TrollPoseParts.Paced(TrollPoseParts.Hips(TrollPoseParts.HipsRest, _brakeHips, TORNADO_SPIN_LEAN, BRAKE_LEAN), settle)
                    .WithPointCycles(hipsHop)
                    .WithAngleCycles(landingLean),
                TrollPoseParts.Torso(TrollPoseParts.Lean(0f), TrollPoseParts.Lean(0f)),
                TrollPoseParts.Paced(TrollPoseParts.Head(0f, BRAKE_HEAD_UP), settle),
                TrollPoseParts.Paced(TrollPoseParts.Club(_spinHand, _spinClub, _brakeHand, _brakeClub, Vector3.zero, Vector3.zero), settle),
                TrollPoseParts.Paced(TrollPoseParts.FreeHand(_spinGripHand, _brakeFreeHand, _spinToBrakeFreeArc), settle),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _brakeStandFoot), settle).WithPointCycles(footHop),
                TrollPoseParts.Paced(TrollPoseParts.Foot(PosePart.RightFoot, Vector3.zero, _brakeRaisedFoot), settle)
            );
        }

        private static PoseTrackPhase BrakeEnd()
        {
            return PoseTrackPhase.Create(
                    "Finish",
                    TrollPoseParts.Hips(_brakeHips, TrollPoseParts.HipsRest, BRAKE_LEAN, 0f),
                    TrollPoseParts.Torso(TrollPoseParts.Lean(0f), TrollPoseParts.Lean(0f)),
                    TrollPoseParts.Head(BRAKE_HEAD_UP, 0f),
                    TrollPoseParts.Club(_brakeHand, _brakeClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, _brakeReturnArc, Vector3.zero),
                    TrollPoseParts.FreeHand(_brakeFreeHand, TrollPoseParts.FreeHandRest, Vector3.zero),
                    TrollPoseParts.Foot(PosePart.LeftFoot, _brakeStandFoot, Vector3.zero),
                    TrollPoseParts.Foot(PosePart.RightFoot, _brakeRaisedFoot, Vector3.zero)
                )
                .WithEase(RETURN_EASE);
        }

        /// <summary>Дубина ещё вынесена вбок: дальше тело уводит оглушение.</summary>
        private static PoseTrackPhase Spin(string name)
        {
            return PoseTrackPhase.Create(
                name,
                TrollPoseParts.Hips(TrollPoseParts.HipsRest, TrollPoseParts.HipsRest, TORNADO_SPIN_LEAN, TORNADO_SPIN_LEAN),
                TrollPoseParts.Club(_spinHand, _spinClub, _spinHand, _spinClub, Vector3.zero, Vector3.zero)
            );
        }

        private static PoseTrackPhase Guard(string name)
        {
            return PoseTrackPhase.Create(
                name,
                TrollPoseParts.Hips(TrollPoseParts.HipsRest, TrollPoseParts.HipsRest, 0f, 0f),
                TrollPoseParts.Club(TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, TrollPoseParts.GuardHand, TrollPoseParts.GuardClub, Vector3.zero, Vector3.zero)
            );
        }

        /// <summary>Одна полуволна смещения с начала фазы; вторая, нулевая, уходит за её конец.</summary>
        private static PosePointCycle Crouch(Vector3 offset, float frequency)
        {
            return PosePointCycle.Create(offset).WithNegativeAmplitude(Vector3.zero).WithFrequency(frequency);
        }

        /// <summary>Лёжа стопы позади, повёрнуты вместе с телом носком вниз.</summary>
        private static PosePartKey LyingFoot()
        {
            return PosePartKey.At(_flopFeet).WithLean(FLOP_FEET_LEAN);
        }

        /// <summary>Задняя стопа на доводке размаха: пятка оторвана, тело провернулось на носке.</summary>
        private static PosePartKey SweepPivotFoot()
        {
            return PosePartKey.At(_sweepPivotFoot).WithLean(SWEEP_HEEL_LIFT);
        }

        private static PosePartKey Twisted(float degrees)
        {
            return PosePartKey.At(Vector3.zero).WithTwist(degrees);
        }
    }
}

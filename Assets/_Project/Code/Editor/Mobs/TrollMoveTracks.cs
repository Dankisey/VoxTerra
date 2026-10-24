using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Combat.Actions;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollMoveTracks
    {
        private const float WIND_END_SHARE = 0.8f;
        private const float SEAT_EASE = 1f;
        private const float SWING_EASE = 0.6f;
        private const float RETURN_EASE = 0.7f;
        private const float HALF_WAVE = 0.5f;

        private const float SEAT_LEAN = -60f;
        private const float SEAT_HEAD_LEAN = -70f;
        private const float SEAT_TORSO_HEIGHT_SHARE = 0.9f;
        private readonly Vector3 _seatHips = new Vector3(0f, 0.5f, -0.05f);
        private readonly Vector3 _seatLeftHand = new Vector3(-0.85f, 0.16f, -0.6f);
        private readonly Vector3 _seatRightHand = new Vector3(0.85f, 0.125f, -0.2f);
        private readonly Vector3 _seatFoot = new Vector3(0f, 0f, 0.55f);

        private readonly Vector3 _seatClub = new Vector3(0.42f, -0.18f, 0.9f);

        private const float SWEEP_WIND_TWIST = 30f;
        private const float SWEEP_FOLLOW_TWIST = -55f;
        private const float SWEEP_WIND_HIPS_TWIST = 20f;
        private const float SWEEP_FOLLOW_HIPS_TWIST = -40f;
        private const float SWEEP_LEAN = 14f;
        private const float SWEEP_HEEL_LIFT = 25f;
        private readonly Vector3 _sweepLoadFoot = new Vector3(0f, 0.12f, -0.05f);
        private readonly Vector3 _sweepStrideFoot = new Vector3(-0.05f, 0f, 0.2f);
        private readonly Vector3 _sweepPivotFoot = new Vector3(0f, 0.1f, 0f);
        private readonly Vector3 _sweepWindHand = new Vector3(0.9f, 1.85f, 0f);
        private readonly Vector3 _sweepWindClub = new Vector3(0.2f, 0.75f, -0.6f);
        private readonly Vector3 _sweepFollowHand = new Vector3(-0.7f, 0.5f, 0.85f);
        private readonly Vector3 _sweepFollowClub = new Vector3(-0.9f, -0.25f, 0.4f);
        private readonly Vector3 _sweepWindArc = new Vector3(0.4f, 0.3f, 0f);
        private readonly Vector3 _sweepHandArc = new Vector3(0f, 0.15f, 1.1f);
        private readonly Vector3 _sweepTipArc = new Vector3(0f, 0f, 2.2f);
        private readonly Vector3 _sweepReturnArc = new Vector3(0.1f, 0.3f, 0.4f);
        private readonly Vector3 _sweepReturnTipArc = new Vector3(0f, 1.4f, 0f);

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
        private readonly Vector3 _flopCrouch = new Vector3(0f, -0.1f, 0f);
        private readonly Vector3 _flopClubRaise = new Vector3(0.15f, 0.5f, 0.3f);
        private readonly Vector3 _flopFreeArmBack = new Vector3(0f, 0.5f, -0.7f);
        private readonly Vector3 _flopFlightHand = new Vector3(0.85f, 1.75f, 1.2f);
        private readonly Vector3 _flopFlightArc = new Vector3(0.35f, 0.25f, 0f);
        private readonly Vector3 _flopFlightClub = new Vector3(0.1f, 0.8f, -0.6f);
        private readonly Vector3 _flopFlightFreeHand = new Vector3(-0.85f, 1.7f, 1.2f);
        private readonly Vector3 _flopSlamTipArc = new Vector3(0f, 1.2f, 1.2f);
        private readonly Vector3 _flopHips = new Vector3(0f, 0.5f, 0.55f);
        private readonly Vector3 _flopFeet = new Vector3(0f, 0.12f, -0.4f);
        private readonly Vector3 _flopPushHand = new Vector3(0.8f, 0.16f, 1.35f);
        private readonly Vector3 _flopPushClub = new Vector3(0.5f, 0f, 0.85f);
        private readonly Vector3 _flopPushFreeHand = new Vector3(-0.8f, 0.16f, 1.3f);
        private readonly Vector3 _flopHand = new Vector3(0.95f, 0.25f, 1.3f);
        private readonly Vector3 _flopClub = new Vector3(0.55f, -0.05f, 0.85f);
        private readonly Vector3 _flopFreeHand = new Vector3(-0.95f, 0.25f, 1.2f);
        private readonly Vector3 _flopRiseClubArc = new Vector3(0.5f, 0.4f, 0.3f);
        private readonly Vector3 _flopRiseFreeArc = new Vector3(-0.5f, 0.4f, 0f);

        private const float TORNADO_WIND_TWIST = 50f;
        private const float TORNADO_WIND_HIPS_TWIST = 30f;
        private const float TORNADO_WIND_LEAN = 8f;
        private readonly Vector3 _tornadoWindHips = new Vector3(0f, 0.33f, 0f);
        private readonly Vector3 _tornadoWindHand = new Vector3(1.0f, 0.95f, -0.1f);
        private readonly Vector3 _tornadoWindClub = new Vector3(0.15f, -0.37f, -0.92f);
        private readonly Vector3 _tornadoWindArc = new Vector3(0.6f, 0.1f, 0f);
        private readonly Vector3 _tornadoWindFreeHand = new Vector3(-0.9f, 1.1f, 0.5f);

        private const float TORNADO_SPIN_LEAN = -15f;
        private const float SHORT_SPIN_ENTRY_SHARE = 0.15f;
        private const float LONG_SPIN_ENTRY_SHARE = 0.075f;
        private const float SPIN_BOBS = 4f;
        private readonly Vector3 _spinBob = new Vector3(0f, 0.03f, 0f);
        private readonly Vector3 _spinHand = new Vector3(1.3f, 1.15f, 0.6f);
        private readonly Vector3 _spinClub = new Vector3(1f, 0.1f, 0.2f);

        private const float BRAKE_SETTLE_SHARE = 0.2f;
        private const float BRAKE_LEAN = 70f;
        private const float BRAKE_HEAD_UP = -25f;
        private const float BRAKE_HOPS = 5f;
        private const float BRAKE_HOP_SHARE = 0.9f;
        private const float BRAKE_LANDING_LEAN = 5f;
        private readonly Vector3 _brakeHips = new Vector3(0.05f, 0.54f, 0.05f);
        private readonly Vector3 _brakeHop = new Vector3(0f, 0.17f, 0f);
        private readonly Vector3 _brakeLanding = new Vector3(0f, 0.06f, 0f);
        private readonly Vector3 _brakeFootHop = new Vector3(0f, 0.12f, 0f);
        private readonly Vector3 _brakeStandFoot = new Vector3(0.05f, 0f, 0.35f);
        private readonly Vector3 _brakeRaisedFoot = new Vector3(0f, 0.65f, -0.85f);
        private readonly Vector3 _brakeHand = new Vector3(1f, 0.85f, 0.85f);
        private readonly Vector3 _brakeClub = new Vector3(1f, 0f, 0.2f);
        private readonly Vector3 _brakeFreeHand = new Vector3(-1f, 0.85f, 0.85f);
        private readonly Vector3 _brakeReturnArc = new Vector3(0.3f, 0.1f, 0.2f);
        private readonly Vector3 _spinToBrakeFreeArc = new Vector3(0f, 0.5f, 1.4f);

        private readonly Vector3 _spinGripHand = new Vector3(1.0f, 1.12f, 0.55f);
        private readonly PoseTrackFactory _poseTrackFactory = new PoseTrackFactory();
        private readonly TrollPoseParts _trollPoseParts = new TrollPoseParts();
        public PoseTrack StaggerSeat()
        {
            PoseTrackPhase seated = new PoseTrackPhase(
                    "Seated",
                new PosePartMotion(PosePart.Hips, new PosePartKey(_seatHips).WithLean(SEAT_LEAN)),
                new PosePartMotion(PosePart.Torso, new PosePartKey(Vector3.zero).WithHeightShare(SEAT_TORSO_HEIGHT_SHARE)),
                new PosePartMotion(PosePart.Head, new PosePartKey(Vector3.zero).WithLean(SEAT_HEAD_LEAN)),
                new PosePartMotion(PosePart.FreeHand, new PosePartKey(_seatLeftHand)).WithSpace(PoseSpace.Ground),
                new PosePartMotion(PosePart.WeaponHand, new PosePartKey(_seatRightHand).WithWeapon(_seatClub.normalized, 0f)).WithSpace(PoseSpace.Ground).WithReachLimit(),
                new PosePartMotion(PosePart.LeftFoot, new PosePartKey(_seatFoot)).WithSpace(PoseSpace.StanceFoot).WithReachLimit(),
                new PosePartMotion(PosePart.RightFoot, new PosePartKey(_seatFoot)).WithSpace(PoseSpace.StanceFoot).WithReachLimit()
                )
                .WithEase(SEAT_EASE);

            return _poseTrackFactory.Create(seated);
        }

        public PoseTrack Sweep()
        {
            PoseProgress wind = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, WIND_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            Vector3 rest = _trollPoseParts.HipsRest;

            PosePartKey windHips = new PosePartKey(rest).WithTwist(SWEEP_WIND_HIPS_TWIST);
            PosePartKey followHips = new PosePartKey(rest).WithLean(SWEEP_LEAN).WithTwist(SWEEP_FOLLOW_HIPS_TWIST);
            PosePartKey windTorso = Twisted(SWEEP_WIND_TWIST - SWEEP_WIND_HIPS_TWIST);
            PosePartKey followTorso = Twisted(SWEEP_FOLLOW_TWIST - SWEEP_FOLLOW_HIPS_TWIST);

            PoseTrackPhase windup = new PoseTrackPhase(
                "Windup",
                _trollPoseParts.Paced(_trollPoseParts.Hips(new PosePartKey(rest), windHips), wind),
                _trollPoseParts.Paced(_trollPoseParts.Torso(_trollPoseParts.Lean(0f), windTorso), wind),
                _trollPoseParts.Paced(_trollPoseParts.Head(0f, 0f), wind),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(_trollPoseParts.GuardHand, _trollPoseParts.GuardClub, _sweepWindHand, _sweepWindClub, _sweepWindArc, Vector3.zero), wind),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _sweepLoadFoot), wind).YieldingToWalking()
            );
            PoseTrackPhase active = new PoseTrackPhase(
                    "Active",
                _trollPoseParts.Hips(windHips, followHips),
                _trollPoseParts.Torso(windTorso, followTorso),
                _trollPoseParts.Head(0f, 0f),
                _trollPoseParts.Club(_sweepWindHand, _sweepWindClub, _sweepFollowHand, _sweepFollowClub, _sweepHandArc, _sweepTipArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, _sweepLoadFoot, _sweepStrideFoot).YieldingToWalking(),
                _trollPoseParts.Foot(PosePart.RightFoot, new PosePartKey(Vector3.zero), SweepPivotFoot()).YieldingToWalking()
                )
                .WithEase(SWING_EASE);
            PoseTrackPhase recovery = new PoseTrackPhase(
                    "Recovery",
                _trollPoseParts.Hips(followHips, new PosePartKey(rest)),
                _trollPoseParts.Torso(followTorso, _trollPoseParts.Lean(0f)),
                _trollPoseParts.Head(0f, 0f),
                _trollPoseParts.Club(_sweepFollowHand, _sweepFollowClub,
                    _trollPoseParts.GuardHand,
                    _trollPoseParts.GuardClub, _sweepReturnArc, _sweepReturnTipArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, _sweepStrideFoot, Vector3.zero).YieldingToWalking(),
                _trollPoseParts.Foot(PosePart.RightFoot, SweepPivotFoot(), new PosePartKey(Vector3.zero)).YieldingToWalking()
                )
                .WithEase(RETURN_EASE);

            return _poseTrackFactory.Create(windup, active, recovery, Guard("Finish"));
        }

        public PoseTrack BellyFlop(float launchShare)
        {
            Vector3 rest = _trollPoseParts.HipsRest;

            float crouchFrequency = HALF_WAVE / launchShare;
            PoseProgress flight = new PoseProgress(PoseProgressSource.Phase).WithRange(launchShare, 1f).WithCurve(PoseProgressCurve.Linear);
            PoseProgress turn = new PoseProgress(PoseProgressSource.Phase).WithRange(launchShare + FLOP_TURN_DELAY_SHARE, 1f).WithCurve(PoseProgressCurve.Linear);
            PoseAngleCycle crouchLean = new PoseAngleCycle(PoseAngleChannel.Lean, FLOP_CROUCH_LEAN).WithNegativeAmplitude(0f).WithFrequency(crouchFrequency);
            PoseTrackPhase windup = new PoseTrackPhase(
                "Windup",
                _trollPoseParts.Paced(_trollPoseParts.Hips(rest, _flopHips, 0f, FLOP_LEAN), turn)
                    .WithPointCycles(Crouch(_flopCrouch, crouchFrequency))
                    .WithAngleCycles(crouchLean),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Paced(_trollPoseParts.Head(0f, FLOP_HEAD_LEAN), flight),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(
                        _trollPoseParts.GuardHand,
                        _trollPoseParts.GuardClub, _flopFlightHand, _flopFlightClub, _flopFlightArc, Vector3.zero), flight)
                    .WithPointCycles(Crouch(_flopClubRaise, crouchFrequency)),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_trollPoseParts.FreeHandRest, _flopFlightFreeHand, Vector3.zero), flight)
                    .WithPointCycles(Crouch(_flopFreeArmBack, crouchFrequency)),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, new PosePartKey(Vector3.zero), LyingFoot()), flight),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.RightFoot, new PosePartKey(Vector3.zero), LyingFoot()), flight)
            );
            PoseTrackPhase active = new PoseTrackPhase(
                "Active",
                _trollPoseParts.Hips(_flopHips, _flopHips, FLOP_LEAN, FLOP_LEAN),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Head(FLOP_HEAD_LEAN, FLOP_HEAD_LEAN),
                _trollPoseParts.Club(_flopFlightHand, _flopFlightClub, _flopHand, _flopClub, Vector3.zero, _flopSlamTipArc),
                _trollPoseParts.FreeHand(_flopFlightFreeHand, _flopFreeHand, Vector3.zero),
                _trollPoseParts.Foot(PosePart.LeftFoot, LyingFoot(), LyingFoot()),
                _trollPoseParts.Foot(PosePart.RightFoot, LyingFoot(), LyingFoot())
            );
            PoseProgress gather = new PoseProgress(PoseProgressSource.Phase).WithRange(FLOP_GATHER_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseTrackPhase lying = new PoseTrackPhase(
                "Recovery",
                _trollPoseParts.Hips(_flopHips, _flopHips, FLOP_LEAN, FLOP_LEAN),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Head(FLOP_HEAD_LEAN, FLOP_HEAD_LEAN),
                _trollPoseParts.Paced(_trollPoseParts.Club(_flopHand, _flopClub, _flopPushHand, _flopPushClub, Vector3.zero, Vector3.zero), gather),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_flopFreeHand, _flopPushFreeHand, Vector3.zero), gather),
                _trollPoseParts.Foot(PosePart.LeftFoot, LyingFoot(), LyingFoot()),
                _trollPoseParts.Foot(PosePart.RightFoot, LyingFoot(), LyingFoot())
            );

            PoseProgress pushOff = new PoseProgress(PoseProgressSource.Phase).WithRange(FLOP_PUSH_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress feetUnder = new PoseProgress(PoseProgressSource.Phase).WithRange(FLOP_FEET_SWING_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress standUp = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, FLOP_UPRIGHT_SHARE);
            PoseTrackPhase rising = new PoseTrackPhase(
                    "Finish",
                _trollPoseParts.Paced(_trollPoseParts.Hips(_flopHips, rest, FLOP_LEAN, 0f), standUp),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Paced(_trollPoseParts.Head(FLOP_HEAD_LEAN, 0f), standUp),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(_flopPushHand, _flopPushClub,
                        _trollPoseParts.GuardHand,
                        _trollPoseParts.GuardClub, _flopRiseClubArc, Vector3.zero), pushOff),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_flopPushFreeHand, _trollPoseParts.FreeHandRest, _flopRiseFreeArc), pushOff),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, LyingFoot(), new PosePartKey(Vector3.zero)), feetUnder),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.RightFoot, LyingFoot(), new PosePartKey(Vector3.zero)), feetUnder)
                )
                .WithEase(FLOP_RISE_EASE);

            return _poseTrackFactory.Create(windup, active, lying, rising);
        }

        public PoseTrack Tornado(bool brakesOnOneLeg)
        {
            PoseProgress wind = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, WIND_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            Vector3 rest = _trollPoseParts.HipsRest;
            PosePartKey windHips = new PosePartKey(_tornadoWindHips).WithLean(TORNADO_WIND_LEAN).WithTwist(TORNADO_WIND_HIPS_TWIST);
            PosePartKey windTorso = Twisted(TORNADO_WIND_TWIST - TORNADO_WIND_HIPS_TWIST);

            PoseTrackPhase windup = new PoseTrackPhase(
                "Windup",
                _trollPoseParts.Paced(_trollPoseParts.Hips(new PosePartKey(rest), windHips), wind),
                _trollPoseParts.Paced(_trollPoseParts.Torso(_trollPoseParts.Lean(0f), windTorso), wind),
                _trollPoseParts.Paced(_trollPoseParts.Head(0f, 0f), wind),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(
                        _trollPoseParts.GuardHand,
                        _trollPoseParts.GuardClub, _tornadoWindHand, _tornadoWindClub, _tornadoWindArc, Vector3.zero), wind),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_trollPoseParts.FreeHandRest, _tornadoWindFreeHand, Vector3.zero), wind)
            );

            // Keep spin entry duration equal across different phase lengths.
            float entryShare = brakesOnOneLeg ? SHORT_SPIN_ENTRY_SHARE : LONG_SPIN_ENTRY_SHARE;
            PoseProgress breakIntoSpin = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, entryShare).WithCurve(PoseProgressCurve.SmoothStep);
            PoseTrackPhase active = new PoseTrackPhase(
                "Active",
                _trollPoseParts.Paced(_trollPoseParts.Hips(windHips, new PosePartKey(rest).WithLean(TORNADO_SPIN_LEAN)), breakIntoSpin)
                    .WithPointCycles(new PosePointCycle(_spinBob).WithFrequency(SPIN_BOBS)),
                _trollPoseParts.Paced(_trollPoseParts.Torso(windTorso, _trollPoseParts.Lean(0f)), breakIntoSpin),
                _trollPoseParts.Head(0f, 0f),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(_tornadoWindHand, _tornadoWindClub, _spinHand, _spinClub, Vector3.zero, Vector3.zero), breakIntoSpin)
            );

            if (brakesOnOneLeg == false)
                return _poseTrackFactory.Create(windup, active, Spin("Recovery"), Spin("Finish"));

            return _poseTrackFactory.Create(windup, active, Brake(), BrakeEnd());
        }

        public CombatActionPhaseMask TornadoOneHandedPhases =>
            CombatActionPhaseMask.Windup | CombatActionPhaseMask.Recovery | CombatActionPhaseMask.Finish;

        private PoseTrackPhase Brake()
        {
            PoseProgress settle = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, BRAKE_SETTLE_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            PosePointCycle hipsHop = new PosePointCycle(_brakeHop).WithNegativeAmplitude(_brakeLanding).WithPulse(BRAKE_HOP_SHARE).WithFrequency(BRAKE_HOPS);
            PosePointCycle footHop = new PosePointCycle(_brakeFootHop).WithNegativeAmplitude(Vector3.zero).WithPulse(BRAKE_HOP_SHARE).WithFrequency(BRAKE_HOPS);
            PoseAngleCycle landingLean = new PoseAngleCycle(PoseAngleChannel.Lean, 0f).WithNegativeAmplitude(-BRAKE_LANDING_LEAN).WithPulse(BRAKE_HOP_SHARE).WithFrequency(BRAKE_HOPS);

            return new PoseTrackPhase(
                "Recovery",
                _trollPoseParts.Paced(_trollPoseParts.Hips(_trollPoseParts.HipsRest, _brakeHips, TORNADO_SPIN_LEAN, BRAKE_LEAN), settle)
                    .WithPointCycles(hipsHop)
                    .WithAngleCycles(landingLean),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Paced(_trollPoseParts.Head(0f, BRAKE_HEAD_UP), settle),
                _trollPoseParts.Paced(_trollPoseParts.Club(_spinHand, _spinClub, _brakeHand, _brakeClub, Vector3.zero, Vector3.zero), settle),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_spinGripHand, _brakeFreeHand, _spinToBrakeFreeArc), settle),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _brakeStandFoot), settle).WithPointCycles(footHop),
                _trollPoseParts.Paced(_trollPoseParts.Foot(PosePart.RightFoot, Vector3.zero, _brakeRaisedFoot), settle)
            );
        }

        private PoseTrackPhase BrakeEnd()
        {
            return new PoseTrackPhase(
                    "Finish",
                _trollPoseParts.Hips(_brakeHips, _trollPoseParts.HipsRest, BRAKE_LEAN, 0f),
                _trollPoseParts.Torso(_trollPoseParts.Lean(0f), _trollPoseParts.Lean(0f)),
                _trollPoseParts.Head(BRAKE_HEAD_UP, 0f),
                _trollPoseParts.Club(_brakeHand, _brakeClub, _trollPoseParts.GuardHand, _trollPoseParts.GuardClub, _brakeReturnArc, Vector3.zero),
                _trollPoseParts.FreeHand(_brakeFreeHand, _trollPoseParts.FreeHandRest, Vector3.zero),
                _trollPoseParts.Foot(PosePart.LeftFoot, _brakeStandFoot, Vector3.zero),
                _trollPoseParts.Foot(PosePart.RightFoot, _brakeRaisedFoot, Vector3.zero)
                )
                .WithEase(RETURN_EASE);
        }

        private PoseTrackPhase Spin(string name)
        {
            return new PoseTrackPhase(
                name,
                _trollPoseParts.Hips(_trollPoseParts.HipsRest, _trollPoseParts.HipsRest, TORNADO_SPIN_LEAN, TORNADO_SPIN_LEAN),
                _trollPoseParts.Club(_spinHand, _spinClub, _spinHand, _spinClub, Vector3.zero, Vector3.zero)
            );
        }

        private PoseTrackPhase Guard(string name)
        {
            return new PoseTrackPhase(
                name,
                _trollPoseParts.Hips(_trollPoseParts.HipsRest, _trollPoseParts.HipsRest, 0f, 0f),
                _trollPoseParts.Club(
                    _trollPoseParts.GuardHand,
                    _trollPoseParts.GuardClub,
                    _trollPoseParts.GuardHand,
                    _trollPoseParts.GuardClub, Vector3.zero, Vector3.zero)
            );
        }

        private PosePointCycle Crouch(Vector3 offset, float frequency)
        {
            return new PosePointCycle(offset).WithNegativeAmplitude(Vector3.zero).WithFrequency(frequency);
        }

        private PosePartKey LyingFoot()
        {
            return new PosePartKey(_flopFeet).WithLean(FLOP_FEET_LEAN);
        }

        private PosePartKey SweepPivotFoot()
        {
            return new PosePartKey(_sweepPivotFoot).WithLean(SWEEP_HEEL_LIFT);
        }

        private PosePartKey Twisted(float degrees)
        {
            return new PosePartKey(Vector3.zero).WithTwist(degrees);
        }
    }
}

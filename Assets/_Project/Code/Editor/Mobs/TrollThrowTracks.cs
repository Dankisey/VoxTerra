using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class TrollThrowTracks
    {
        public readonly Vector3 HoldingHand = new Vector3(-0.9f, 1.92f, -0.2f);

        public readonly Vector3 GrabbingHand = new Vector3(-0.8f, 0.3f, 0.4f);

        private const float LIFT_END_SHARE = 0.67f;
        private const float RELEASE_EASE = 0.5f;
        private const float RETURN_EASE = 0.7f;

        private const float REACH_LEAN = 20f;
        private const float REACH_TWIST = -15f;
        private const float REACH_START_SHARE = 0.13f;
        private const float REACH_PULSE_SHARE = 1.2f;
        private readonly Vector3 _reachCrouch = new Vector3(0f, -0.02f, 0.04f);

        private const float WIND_LEAN = -10f;
        private const float WIND_TWIST = -20f;
        private const float WIND_HIPS_TWIST = -8f;
        private const float THROW_LEAN = 18f;
        private const float THROW_TWIST = 20f;
        private const float THROW_HIPS_TWIST = 8f;
        private const float HEAD_FOLLOW = 10f;
        private readonly Vector3 _windHips = new Vector3(0f, 0.375f, -0.04f);
        private readonly Vector3 _throwHips = new Vector3(0f, 0.36f, 0.06f);
        private readonly Vector3 _releaseHand = new Vector3(-0.45f, 2f, 0.95f);
        private readonly Vector3 _followHand = new Vector3(-0.2f, 0.85f, 1.05f);
        private readonly Vector3 _liftArc = new Vector3(0.1f, -0.95f, 0.55f);
        private readonly Vector3 _releaseArc = new Vector3(0f, 0.35f, 0.1f);
        private readonly Vector3 _followArc = new Vector3(-0.1f, 0.1f, 0.35f);
        private readonly Vector3 _returnArc = new Vector3(-0.35f, 0.1f, 0.3f);
        private readonly Vector3 _strideFoot = new Vector3(0f, 0f, 0.15f);

        private const float STARE_HEAD_LEAN = 25f;
        private const float PUZZLED_LOOK_DEGREES = 35f;
        private const float PUZZLED_LOOKS = 1.5f;
        private const float LOOK_AROUND_START_SHARE = 0.25f;
        private const float DROP_START_SHARE = 0.8f;
        private readonly Vector3 _staringHand = new Vector3(-0.45f, 1.35f, 0.75f);
        private readonly Vector3 _raiseToEyesArc = new Vector3(-0.3f, -0.1f, 0.35f);
        private readonly Vector3 _dropArc = new Vector3(-0.2f, 0f, 0.15f);
        private readonly PoseTrackFactory _poseTrackFactory = new PoseTrackFactory();
        private readonly TrollPoseParts _trollPoseParts = new TrollPoseParts();
        public PoseTrack Throw()
        {
            PoseProgress grabAndLift = new PoseProgress(PoseProgressSource.Phase).WithRange(0f, LIFT_END_SHARE).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress windBack = new PoseProgress(PoseProgressSource.Phase).WithRange(LIFT_END_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PosePartKey windHips = new PosePartKey(_windHips).WithLean(WIND_LEAN).WithTwist(WIND_HIPS_TWIST);
            PosePartKey throwHips = new PosePartKey(_throwHips).WithLean(THROW_LEAN).WithTwist(THROW_HIPS_TWIST);
            PosePartKey windTorso = Twisted(WIND_TWIST - WIND_HIPS_TWIST);
            PosePartKey throwTorso = Twisted(THROW_TWIST - THROW_HIPS_TWIST);
            Quaternion reachTurn = TurnOf(REACH_LEAN, 0f, REACH_TWIST);
            Quaternion windTurn = TurnOf(WIND_LEAN, WIND_HIPS_TWIST, WIND_TWIST - WIND_HIPS_TWIST);
            Quaternion throwTurn = TurnOf(THROW_LEAN, THROW_HIPS_TWIST, THROW_TWIST - THROW_HIPS_TWIST);
            Vector3 reachClubShift = CarriedHandOf(_trollPoseParts.HipsRest + _reachCrouch, reachTurn) - _trollPoseParts.GuardHand;
            Vector3 windHand = CarriedHandOf(_windHips, windTurn);
            Vector3 windClub = windTurn * _trollPoseParts.GuardClub;
            Vector3 throwHand = CarriedHandOf(_throwHips, throwTurn);
            Vector3 throwClub = throwTurn * _trollPoseParts.GuardClub;

            PoseTrackPhase windup = new PoseTrackPhase(
                "Windup",
                _trollPoseParts.Paced(_trollPoseParts.Hips(new PosePartKey(_trollPoseParts.HipsRest), windHips), windBack)
                    .WithPointCycles(ReachDip(_reachCrouch))
                    .WithAngleCycles(ReachLean()),
                _trollPoseParts.Paced(_trollPoseParts.Torso(Twisted(0f), windTorso), windBack)
                    .WithAngleCycles(ReachTwist()),
                _trollPoseParts.Head(0f, 0f),
                _trollPoseParts.Paced(
                    _trollPoseParts.Club(_trollPoseParts.GuardHand, _trollPoseParts.GuardClub, windHand, windClub, Vector3.zero, Vector3.zero), windBack)
                    .WithPointCycles(ReachDip(reachClubShift)),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_trollPoseParts.FreeHandRest, HoldingHand, _liftArc), grabAndLift)
            );
            PoseTrackPhase release = new PoseTrackPhase(
                    "Active",
                _trollPoseParts.Hips(windHips, throwHips),
                _trollPoseParts.Torso(windTorso, throwTorso),
                _trollPoseParts.Head(0f, HEAD_FOLLOW),
                _trollPoseParts.Club(windHand, windClub, throwHand, throwClub, Vector3.zero, Vector3.zero),
                _trollPoseParts.FreeHand(HoldingHand, _releaseHand, _releaseArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, Vector3.zero, _strideFoot).YieldingToWalking()
                )
                .WithEase(RELEASE_EASE);
            PoseTrackPhase follow = new PoseTrackPhase(
                    "Recovery",
                _trollPoseParts.Hips(throwHips, new PosePartKey(_trollPoseParts.HipsRest)),
                _trollPoseParts.Torso(throwTorso, Twisted(0f)),
                _trollPoseParts.Head(HEAD_FOLLOW, 0f),
                _trollPoseParts.Club(throwHand, throwClub, _trollPoseParts.GuardHand, _trollPoseParts.GuardClub, Vector3.zero, Vector3.zero),
                _trollPoseParts.FreeHand(_releaseHand, _trollPoseParts.FreeHandRest, _followArc + _returnArc),
                _trollPoseParts.Foot(PosePart.LeftFoot, _strideFoot, Vector3.zero).YieldingToWalking()
                )
                .WithEase(RETURN_EASE);

            return _poseTrackFactory.Create(windup, release, follow, Guard("Finish"));
        }

        public PoseTrack EmptyHand()
        {
            PoseProgress drop = new PoseProgress(PoseProgressSource.Phase).WithRange(DROP_START_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PoseProgress lookUp = new PoseProgress(PoseProgressSource.Phase).WithRange(LOOK_AROUND_START_SHARE, DROP_START_SHARE).WithCurve(PoseProgressCurve.SmoothStep);

            PoseTrackPhase raise = new PoseTrackPhase(
                "Windup",
                new PosePartMotion(PosePart.Hips, new PosePartKey(_trollPoseParts.HipsRest), new PosePartKey(_trollPoseParts.HipsRest)),
                _trollPoseParts.Head(0f, STARE_HEAD_LEAN),
                StillClub(),
                _trollPoseParts.FreeHand(HoldingHand, _staringHand, _raiseToEyesArc)
            );
            PoseTrackPhase stare = new PoseTrackPhase(
                "Active",
                new PosePartMotion(PosePart.Hips, new PosePartKey(_trollPoseParts.HipsRest), new PosePartKey(_trollPoseParts.HipsRest)),
                _trollPoseParts.Head(STARE_HEAD_LEAN, STARE_HEAD_LEAN),
                StillClub(),
                _trollPoseParts.FreeHand(_staringHand, _staringHand, Vector3.zero)
            );
            PoseTrackPhase puzzled = new PoseTrackPhase(
                "Recovery",
                new PosePartMotion(PosePart.Hips, new PosePartKey(_trollPoseParts.HipsRest), new PosePartKey(_trollPoseParts.HipsRest)),
                _trollPoseParts.Paced(_trollPoseParts.Head(STARE_HEAD_LEAN, 0f), lookUp)
                    .WithAngleCycles(new PoseAngleCycle(PoseAngleChannel.Twist, PUZZLED_LOOK_DEGREES).WithFrequency(PUZZLED_LOOKS)),
                StillClub(),
                _trollPoseParts.Paced(_trollPoseParts.FreeHand(_staringHand, _trollPoseParts.FreeHandRest, _dropArc), drop)
            );

            return _poseTrackFactory.Create(raise, stare, puzzled, Guard("Finish"));
        }

        private PosePartMotion StillClub()
        {
            return _trollPoseParts.Club(
                _trollPoseParts.GuardHand,
                _trollPoseParts.GuardClub,
                _trollPoseParts.GuardHand,
                _trollPoseParts.GuardClub, Vector3.zero, Vector3.zero);
        }

        private Quaternion TurnOf(float hipsLean, float hipsTwist, float torsoTwist)
        {
            return Quaternion.AngleAxis(hipsTwist, Vector3.up) * Quaternion.AngleAxis(hipsLean, Vector3.right) * Quaternion.AngleAxis(torsoTwist, Vector3.up);
        }

        private Vector3 CarriedHandOf(Vector3 hips, Quaternion turn)
        {
            return hips + turn * (_trollPoseParts.GuardHand - _trollPoseParts.HipsRest);
        }

        private PosePointCycle ReachDip(Vector3 shift)
        {
            return new PosePointCycle(shift).WithNegativeAmplitude(Vector3.zero).WithPulse(REACH_PULSE_SHARE * LIFT_END_SHARE).WithOffset(-REACH_START_SHARE);
        }

        private PoseAngleCycle ReachLean()
        {
            return new PoseAngleCycle(PoseAngleChannel.Lean, REACH_LEAN).WithNegativeAmplitude(0f).WithPulse(REACH_PULSE_SHARE * LIFT_END_SHARE).WithOffset(-REACH_START_SHARE);
        }

        private PoseAngleCycle ReachTwist()
        {
            return new PoseAngleCycle(PoseAngleChannel.Twist, REACH_TWIST).WithNegativeAmplitude(0f).WithPulse(REACH_PULSE_SHARE * LIFT_END_SHARE).WithOffset(-REACH_START_SHARE);
        }

        private PoseTrackPhase Guard(string name)
        {
            return new PoseTrackPhase(
                name,
                _trollPoseParts.Hips(new PosePartKey(_trollPoseParts.HipsRest), new PosePartKey(_trollPoseParts.HipsRest)),
                StillClub()
            );
        }

        private PosePartKey Twisted(float degrees)
        {
            return new PosePartKey(Vector3.zero).WithTwist(degrees);
        }
    }
}

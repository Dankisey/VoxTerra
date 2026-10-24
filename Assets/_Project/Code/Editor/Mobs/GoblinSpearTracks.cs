using _Project.Code.Client.Presentation.Characters.Poses;
using UnityEngine;

namespace _Project.Code.Editor.Mobs
{
    public sealed class GoblinSpearTracks
    {
        public readonly Vector3 HipsRest = new Vector3(0f, 0.5f, 0f);

        public readonly Vector3 GuardHand = new Vector3(0.25f, 0.85f, 0.45f);
        public readonly Vector3 GuardSpear = new Vector3(0.05f, 0.25f, 1f);

        private const float RETURN_EASE = 0.7f;
        private const float STRIKE_EASE = 0.4f;
        private const float RETURN_START_SHARE = 0.7f;

        private const float THRUST_WIND_TWIST = 15f;
        private const float THRUST_WIND_HIPS_TWIST = 10f;
        private const float THRUST_STRIKE_TWIST = -10f;
        private const float THRUST_STRIKE_HIPS_TWIST = -8f;
        private const float THRUST_WIND_LEAN = -5f;
        private const float THRUST_STRIKE_LEAN = 12f;
        private readonly Vector3 _thrustWindHand = new Vector3(0.3f, 0.85f, 0.05f);
        private readonly Vector3 _thrustStrikeHand = new Vector3(0.15f, 0.9f, 0.95f);
        private readonly Vector3 _thrustStrikeSpear = new Vector3(0f, 0.05f, 1f);
        private readonly Vector3 _thrustStep = new Vector3(0f, 0f, 0.25f);
        private readonly Vector3 _thrustArc = new Vector3(0.05f, 0.05f, 0f);

        private const float RUN_UP_LEAN = 20f;
        private const float DASH_LEAN = 30f;
        private const float RUN_UP_STEPS = 6f;
        private const float DASH_STEPS = 5f;
        private const float RUN_BOBS_PER_STEP = 2f;

        private const float HALF_STEP_OFFSET = 0.5f;
        private readonly Vector3 _runUpHips = new Vector3(0f, 0.42f, -0.05f);
        private readonly Vector3 _dashHips = new Vector3(0f, 0.45f, 0.05f);
        private readonly Vector3 _couchedHand = new Vector3(0.2f, 0.75f, 0.35f);
        private readonly Vector3 _couchedSpear = new Vector3(0f, 0.05f, 1f);
        private readonly Vector3 _dashHand = new Vector3(0.2f, 0.8f, 0.55f);
        private readonly Vector3 _runUpStride = new Vector3(0f, 0f, 0.28f);
        private readonly Vector3 _dashStride = new Vector3(0f, 0f, 0.42f);
        private readonly Vector3 _runLift = new Vector3(0f, 0.25f, 0f);
        private readonly Vector3 _runBob = new Vector3(0f, 0.04f, 0f);

        private const float SKID_LEAN = -25f;
        private const float SKID_TORSO_LEAN = -10f;
        private const float SKID_HEAD_LEAN = -10f;
        private const float SKID_HEEL_LEAN = -30f;
        private const float SKID_JUDDERS = 8f;
        private readonly Vector3 _skidHips = new Vector3(0f, 0.4f, -0.15f);
        private readonly Vector3 _skidFrontFoot = new Vector3(0f, 0f, 0.4f);
        private readonly Vector3 _skidBackFoot = new Vector3(0f, 0.05f, 0.05f);
        private readonly Vector3 _skidHand = new Vector3(0.25f, 1f, 0.25f);
        private readonly Vector3 _skidSpear = new Vector3(0f, 0.6f, 0.8f);
        private readonly Vector3 _skidJudder = new Vector3(0.02f, 0.01f, 0f);

        private const float BOUNCE_LEAN = -20f;
        private const float BOUNCE_HEAD_LEAN = -15f;
        private const float BOUNCE_HOP_SHARE = 0.6f;
        private readonly Vector3 _bounceHips = new Vector3(0f, 0.5f, -0.12f);
        private readonly Vector3 _bounceHop = new Vector3(0f, 0.12f, 0f);
        private readonly Vector3 _bounceHand = new Vector3(0.25f, 1.1f, 0.25f);
        private readonly Vector3 _bounceSpear = new Vector3(0f, 0.8f, 0.6f);
        private readonly PoseTrackFactory _poseTrackFactory = new PoseTrackFactory();
        public PoseTrack Thrust()
        {
            PosePartKey windHips = new PosePartKey(HipsRest).WithLean(THRUST_WIND_LEAN).WithTwist(THRUST_WIND_HIPS_TWIST);
            PosePartKey strikeHips = new PosePartKey(HipsRest).WithLean(THRUST_STRIKE_LEAN).WithTwist(THRUST_STRIKE_HIPS_TWIST);
            PosePartKey windTorso = Twisted(THRUST_WIND_TWIST - THRUST_WIND_HIPS_TWIST);
            PosePartKey strikeTorso = Twisted(THRUST_STRIKE_TWIST - THRUST_STRIKE_HIPS_TWIST);

            PoseTrackPhase windup = new PoseTrackPhase(
                "Windup",
                Hips(new PosePartKey(HipsRest), windHips),
                Torso(Twisted(0f), windTorso),
                Head(0f, 0f),
                Spear(GuardHand, GuardSpear, _thrustWindHand, GuardSpear, _thrustArc),
                Foot(PosePart.LeftFoot, new PosePartKey(Vector3.zero), new PosePartKey(Vector3.zero)).YieldingToWalking()
            );
            PoseTrackPhase active = new PoseTrackPhase(
                    "Active",
                    Hips(windHips, strikeHips),
                    Torso(windTorso, strikeTorso),
                    Head(0f, 0f),
                    Spear(_thrustWindHand, GuardSpear, _thrustStrikeHand, _thrustStrikeSpear, Vector3.zero),
                    Foot(PosePart.LeftFoot, new PosePartKey(Vector3.zero), new PosePartKey(_thrustStep)).YieldingToWalking()
                )
                .WithEase(STRIKE_EASE);
            PoseTrackPhase recovery = new PoseTrackPhase(
                    "Recovery",
                    Hips(strikeHips, new PosePartKey(HipsRest)),
                    Torso(strikeTorso, Twisted(0f)),
                    Head(0f, 0f),
                    Spear(_thrustStrikeHand, _thrustStrikeSpear, GuardHand, GuardSpear, Vector3.zero),
                    Foot(PosePart.LeftFoot, new PosePartKey(_thrustStep), new PosePartKey(Vector3.zero)).YieldingToWalking()
                )
                .WithEase(RETURN_EASE);

            return _poseTrackFactory.Create(windup, active, recovery, Guard("Finish"));
        }

        public PoseTrack Charge()
        {
            PoseTrackPhase runUp = new PoseTrackPhase(
                "Windup",
                Hips(new PosePartKey(_runUpHips).WithLean(RUN_UP_LEAN), new PosePartKey(_runUpHips).WithLean(RUN_UP_LEAN))
                    .WithPointCycles(Bob(RUN_UP_STEPS)),
                Torso(Twisted(0f), Twisted(0f)),
                Head(-RUN_UP_LEAN, -RUN_UP_LEAN),
                Spear(_couchedHand, _couchedSpear, _couchedHand, _couchedSpear, Vector3.zero),
                RunningFoot(PosePart.LeftFoot, _runUpStride, RUN_UP_STEPS, 0f),
                RunningFoot(PosePart.RightFoot, _runUpStride, RUN_UP_STEPS, HALF_STEP_OFFSET)
            );
            PoseTrackPhase dash = new PoseTrackPhase(
                "Active",
                Hips(new PosePartKey(_runUpHips).WithLean(RUN_UP_LEAN), new PosePartKey(_dashHips).WithLean(DASH_LEAN))
                    .WithPointCycles(Bob(DASH_STEPS)),
                Torso(Twisted(0f), Twisted(0f)),
                Head(-RUN_UP_LEAN, -DASH_LEAN),
                Spear(_couchedHand, _couchedSpear, _dashHand, _couchedSpear, Vector3.zero),
                RunningFoot(PosePart.LeftFoot, _dashStride, DASH_STEPS, 0f),
                RunningFoot(PosePart.RightFoot, _dashStride, DASH_STEPS, HALF_STEP_OFFSET)
            );

            PoseProgress back = new PoseProgress(PoseProgressSource.Phase).WithRange(RETURN_START_SHARE, 1f).WithCurve(PoseProgressCurve.SmoothStep);
            PosePartKey skidHips = new PosePartKey(_skidHips).WithLean(SKID_LEAN);
            PoseTrackPhase skid = new PoseTrackPhase(
                "Recovery",
                Paced(Hips(skidHips, new PosePartKey(HipsRest)), back)
                    .WithPointCycles(new PosePointCycle(_skidJudder).WithFrequency(SKID_JUDDERS)),
                Paced(Torso(new PosePartKey(Vector3.zero).WithLean(SKID_TORSO_LEAN), Twisted(0f)), back),
                Paced(Head(SKID_HEAD_LEAN, 0f), back),
                Paced(Spear(_skidHand, _skidSpear, GuardHand, GuardSpear, Vector3.zero), back),
                Paced(Foot(PosePart.RightFoot, new PosePartKey(_skidFrontFoot).WithLean(SKID_HEEL_LEAN), new PosePartKey(Vector3.zero)), back),
                Paced(Foot(PosePart.LeftFoot, new PosePartKey(_skidBackFoot), new PosePartKey(Vector3.zero)), back)
            );

            return _poseTrackFactory.Create(runUp, dash, skid, Guard("Finish"));
        }

        public PoseTrack Bounce()
        {
            PosePartKey bouncedHips = new PosePartKey(_bounceHips).WithLean(BOUNCE_LEAN);
            PoseTrackPhase jolt = new PoseTrackPhase(
                "Windup",
                Hips(new PosePartKey(_dashHips).WithLean(DASH_LEAN), bouncedHips),
                Torso(Twisted(0f), Twisted(0f)),
                Head(-DASH_LEAN, BOUNCE_HEAD_LEAN),
                Spear(_dashHand, _couchedSpear, _bounceHand, _bounceSpear, Vector3.zero)
            );
            PoseTrackPhase stunned = new PoseTrackPhase(
                "Active",
                Hips(bouncedHips, bouncedHips),
                Torso(Twisted(0f), Twisted(0f)),
                Head(BOUNCE_HEAD_LEAN, BOUNCE_HEAD_LEAN),
                Spear(_bounceHand, _bounceSpear, _bounceHand, _bounceSpear, Vector3.zero)
            );
            PoseTrackPhase recover = new PoseTrackPhase(
                    "Recovery",
                    Hips(bouncedHips, new PosePartKey(HipsRest))
                        .WithPointCycles(new PosePointCycle(_bounceHop).WithNegativeAmplitude(Vector3.zero).WithPulse(BOUNCE_HOP_SHARE)),
                    Torso(Twisted(0f), Twisted(0f)),
                    Head(BOUNCE_HEAD_LEAN, 0f),
                    Spear(_bounceHand, _bounceSpear, GuardHand, GuardSpear, Vector3.zero)
                )
                .WithEase(RETURN_EASE);

            return _poseTrackFactory.Create(jolt, stunned, recover, Guard("Finish"));
        }

        private PosePartMotion RunningFoot(PosePart foot, Vector3 stride, float steps, float offset)
        {
            PosePointCycle swing = new PosePointCycle(stride).WithFrequency(steps).WithOffset(offset);
            PosePointCycle lift = new PosePointCycle(_runLift).WithNegativeAmplitude(Vector3.zero)
                .WithWave(PoseCycleWave.Cosine)
                .WithFrequency(steps)
                .WithOffset(offset);

            return Foot(foot, new PosePartKey(Vector3.zero), new PosePartKey(Vector3.zero)).WithPointCycles(swing, lift);
        }

        private PosePointCycle Bob(float steps)
        {
            return new PosePointCycle(_runBob).WithFrequency(steps * RUN_BOBS_PER_STEP);
        }

        private PoseTrackPhase Guard(string name)
        {
            return new PoseTrackPhase(
                name,
                Hips(new PosePartKey(HipsRest), new PosePartKey(HipsRest)),
                Spear(GuardHand, GuardSpear, GuardHand, GuardSpear, Vector3.zero)
            );
        }

        private PosePartMotion Paced(PosePartMotion motion, PoseProgress progress)
        {
            return motion.WithPointProgress(progress).WithAngleProgress(progress);
        }

        private PosePartMotion Hips(PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion(PosePart.Hips, from, to);
        }

        private PosePartMotion Torso(PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion(PosePart.Torso, from, to);
        }

        private PosePartMotion Head(float fromLean, float toLean)
        {
            return new PosePartMotion(PosePart.Head, Twisted(0f).WithLean(fromLean), Twisted(0f).WithLean(toLean)).WithSpace(PoseSpace.Look);
        }

        private PosePartMotion Spear(Vector3 fromHand, Vector3 fromSpear, Vector3 toHand, Vector3 toSpear, Vector3 handArc)
        {
            return new PosePartMotion(
                    PosePart.WeaponHand,
                new PosePartKey(fromHand).WithWeapon(fromSpear.normalized, 0f),
                new PosePartKey(toHand).WithWeapon(toSpear.normalized, 0f)
                )
                .WithArc(handArc);
        }

        private PosePartMotion Foot(PosePart foot, PosePartKey from, PosePartKey to)
        {
            return new PosePartMotion(foot, from, to).WithSpace(PoseSpace.StanceFoot);
        }

        private PosePartKey Twisted(float degrees)
        {
            return new PosePartKey(Vector3.zero).WithTwist(degrees);
        }
    }
}

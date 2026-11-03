using System;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    public sealed class PoseTrackSampler
    {
        public readonly int PartCount = Enum.GetValues(typeof(PosePart)).Length;

        public const float WEAPON_TIP_DISTANCE = 1.469f;

        public const float MIN_PULSE_SHARE = 0.01f;

        public const float MIN_FIRST_HALF_SHARE = 0.3f;
        public const float MAX_FIRST_HALF_SHARE = 0.7f;
        public const float EVEN_FIRST_HALF_SHARE = 0.5f;

        private const float MIN_DIRECTION_LENGTH = 1e-4f;
        private readonly MotionCurve _motionCurve;
        private readonly PosePartGeometryBlender _posePartGeometryBlender;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;

        public PoseTrackSampler(
            MotionCurve motionCurveDependency,
            PosePartGeometryBlender posePartGeometryBlenderDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency
        )
        {
            _motionCurve = motionCurveDependency;
            _posePartGeometryBlender = posePartGeometryBlenderDependency;
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
        }

        public void Sample(PoseTrackPhase phase, float phaseShare, PosePartSample[] samples)
        {
            Sample(phase, phaseShare, new PoseCycleTime(phaseShare, phaseShare), samples);
        }

        public void Sample(PoseTrackPhase phase, float phaseShare, in PoseCycleTime clocks, PosePartSample[] samples)
        {
            Array.Clear(samples, 0, samples.Length);

            if (phase == null)
                return;

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion != null)
                    samples[(int)motion.Part] = SampleOf(motion, phase, phaseShare, clocks);
            }
        }

        public void Blend(PosePartSample[] first, PosePartSample[] second, float share, PosePartSample[] output)
        {
            float blend = math.saturate(share);

            for (int index = 0; index < PartCount; index++)
            {
                PosePartSample from = first[index];
                PosePartSample to = second[index];

                if (from.IsPosed == false || to.IsPosed == false)
                {
                    output[index] = from.IsPosed
                        ? from.WithPartWeight(from.PartWeight * (1f - blend), true)
                        : to.IsPosed ? to.WithPartWeight(to.PartWeight * blend, true) : default;

                    continue;
                }

                bool isCompatible = from.Geometry.CanBlendWith(to.Geometry)
                    && from.Space == to.Space
                    && from.HasReachLimit == to.HasReachLimit
                    && from.KeepsWalkerStance == to.KeepsWalkerStance;

                if (isCompatible == false && blend > 0f && blend < 1f)
                {
                    output[index] = default;

                    continue;
                }

                float3 direction = math.lerp(from.WeaponDirection, to.WeaponDirection, blend);
                float length = math.length(direction);
                output[index] = new PosePartSample(
                    space: blend >= 1f ? to.Space : from.Space,
                    point: math.lerp(from.Point, to.Point, blend),
                    leanDegrees: math.lerp(from.LeanDegrees, to.LeanDegrees, blend),
                    twistDegrees: math.lerp(from.TwistDegrees, to.TwistDegrees, blend),
                    weaponDirection: length >= MIN_DIRECTION_LENGTH ? direction / length : math.up(),
                    weaponRollDegrees: math.lerp(from.WeaponRollDegrees, to.WeaponRollDegrees, blend),
                    heightShare: math.lerp(from.HeightShare, to.HeightShare, blend),
                    hasReachLimit: blend >= 1f ? to.HasReachLimit : from.HasReachLimit,
                    keepsWalkerStance: blend >= 1f ? to.KeepsWalkerStance : from.KeepsWalkerStance,
                    motion: blend >= 1f ? to.Motion : from.Motion,
                    worldPointAddition: math.lerp(from.WorldPointAddition, to.WorldPointAddition, blend),
                    worldLegsAddition: math.lerp(from.WorldLegsAddition, to.WorldLegsAddition, blend),
                    partWeight: math.lerp(from.PartWeight, to.PartWeight, blend),
                    geometry: _posePartGeometryBlender.Blend(from.Geometry, to.Geometry, blend),
                    pointShare: math.lerp(from.PointShare, to.PointShare, blend),
                    fromPoint: math.lerp(from.FromPoint, to.FromPoint, blend),
                    fromPointContribution: math.lerp(from.FromPointContribution, to.FromPointContribution, blend),
                    posePartGeometryFactoryDependency: _posePartGeometryFactory,
                    rollDegrees: math.lerp(from.RollDegrees, to.RollDegrees, blend)
                );
            }
        }

        public float WaveAt(
            PoseCycleClock clock,
            PoseCycleWave wave,
            float frequency,
            float offset,
            float pulseShare,
            float firstHalfShare,
            in PoseCycleTime clocks
        )
        {
            float turns = clocks.Of(clock) * frequency + offset;

            return wave switch
            {
                PoseCycleWave.Cosine => math.cos(2f * math.PI * UnevenTurnsOf(turns, firstHalfShare)),
                PoseCycleWave.Pulse => PulseAt(turns, pulseShare),
                _ => math.sin(2f * math.PI * UnevenTurnsOf(turns, firstHalfShare))
            };
        }

        // Bends time with a smooth curve, so the wave speed never jumps where the halves meet.
        private float UnevenTurnsOf(float turns, float firstHalfShare)
        {
            float share = math.clamp(firstHalfShare, MIN_FIRST_HALF_SHARE, MAX_FIRST_HALF_SHARE);
            bool isEven = share == EVEN_FIRST_HALF_SHARE;

            if (isEven)
                return turns;

            float wholeTurns = math.floor(turns);
            float periodShare = turns - wholeTurns;
            float halfMeetSine = math.sin(math.PI * share);
            float bend = (EVEN_FIRST_HALF_SHARE - share) / (halfMeetSine * halfMeetSine);
            float periodSine = math.sin(math.PI * periodShare);

            return wholeTurns + periodShare + bend * periodSine * periodSine;
        }

        private float PulseAt(float turns, float pulseShare)
        {
            float share = math.max(pulseShare, MIN_PULSE_SHARE);
            float periodShare = turns - math.floor(turns);

            return periodShare < share ? math.sin(2f * math.PI * periodShare / share) : 0f;
        }

        public float ProgressOf(PoseProgress progress, PoseTrackPhase phase, float phaseShare, in PoseCycleTime clocks)
        {
            float source = progress?.Source switch
            {
                PoseProgressSource.Main => clocks.Main,
                PoseProgressSource.Secondary => clocks.Secondary,
                _ => phaseShare
            };
            float start = progress?.Start ?? 0f;
            float end = progress?.End ?? 1f;
            float range = end - start;
            float share = range > 0f ? math.saturate((source - start) / range) : 0f;
            PoseProgressCurve curve = progress?.Curve ?? PoseProgressCurve.Phase;

            return curve switch
            {
                PoseProgressCurve.Linear => share,
                PoseProgressCurve.SmoothStep => share * share * (3f - 2f * share),
                _ => _motionCurve.Eased(_motionCurve.MovingShare(share, phase.HoldShare), phase.Ease)
            };
        }

        private PosePartSample SampleOf(PosePartMotion motion, PoseTrackPhase phase, float phaseShare, in PoseCycleTime clocks)
        {
            PosePartKey from = motion.From;
            PosePartKey to = motion.To;
            float pointShare = phase.IsCycle ? 0f : ProgressOf(motion.PointProgress, phase, phaseShare, clocks);
            float angleShare = phase.IsCycle ? 0f : ProgressOf(motion.AngleProgress, phase, phaseShare, clocks);
            float3 point = phase.IsCycle ? (float3)from.Point : _motionCurve.Arc(from.Point, to.Point, motion.Arc, pointShare);
            float lean = phase.IsCycle ? from.LeanDegrees : math.lerp(from.LeanDegrees, to.LeanDegrees, angleShare);
            float twist = phase.IsCycle ? from.TwistDegrees : math.lerp(from.TwistDegrees, to.TwistDegrees, angleShare);
            float roll = phase.IsCycle ? from.RollDegrees : math.lerp(from.RollDegrees, to.RollDegrees, angleShare);
            float3 worldPoint = float3.zero;
            float3 worldLegs = float3.zero;

            foreach (PosePointCycle cycle in motion.PointCycles)
            {
                if (cycle == null)
                    continue;

                float wave = WaveAt(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, cycle.PulseShare, cycle.FirstHalfShare, clocks);
                float3 addition = (float3)(wave >= 0f ? cycle.PositiveAmplitude : cycle.NegativeAmplitude) * wave;

                if (cycle.InWorldAxes == false)
                    point += addition;
                else if (cycle.Weight == PoseCycleWeight.Legs)
                    worldLegs += addition;
                else
                    worldPoint += addition;
            }

            foreach (PoseAngleCycle cycle in motion.AngleCycles)
            {
                if (cycle == null)
                    continue;

                float wave = WaveAt(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, cycle.PulseShare, cycle.FirstHalfShare, clocks);
                float addition = (wave >= 0f ? cycle.PositiveAmplitude : cycle.NegativeAmplitude) * wave;

                if (cycle.Channel == PoseAngleChannel.Twist)
                    twist += addition;
                else if (cycle.Channel == PoseAngleChannel.Roll)
                    roll += addition;
                else
                    lean += addition;
            }

            return new PosePartSample(
                space: motion.Space,
                point: point,
                leanDegrees: lean,
                twistDegrees: twist,
                weaponDirection: phase.IsCycle ? (float3)from.WeaponDirection : WeaponDirectionOf(motion, point, pointShare),
                weaponRollDegrees: math.lerp(from.WeaponRollDegrees, to.WeaponRollDegrees, angleShare),
                heightShare: math.lerp(from.HeightShare, to.HeightShare, pointShare),
                hasReachLimit: motion.HasReachLimit,
                keepsWalkerStance: motion.KeepsWalkerStance,
                motion: motion,
                worldPointAddition: worldPoint,
                worldLegsAddition: worldLegs,
                pointShare: pointShare,
                fromPoint: from.Point,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                rollDegrees: roll
            );
        }

        private float3 WeaponDirectionOf(PosePartMotion motion, float3 point, float share)
        {
            float3 fromTip = (float3)motion.From.Point + (float3)motion.From.WeaponDirection * WEAPON_TIP_DISTANCE;
            float3 toTip = (float3)motion.To.Point + (float3)motion.To.WeaponDirection * WEAPON_TIP_DISTANCE;
            float3 weapon = _motionCurve.Arc(fromTip, toTip, motion.TipArc, share) - point;
            float length = math.length(weapon);

            return length < MIN_DIRECTION_LENGTH ? math.up() : weapon / length;
        }
    }
}

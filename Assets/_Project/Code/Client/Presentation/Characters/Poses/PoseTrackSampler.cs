using System;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Чистые функции без Unity-объектов: части тела на доле фазы.</summary>
    /// <remarks>Статика — общая формула для слоя дорожки, предпросмотра и тестов; состояние ей не нужно.</remarks>
    public static class PoseTrackSampler
    {
        /// <summary>Сколько частей у дорожки: по одной выборке на каждую.</summary>
        public static readonly int PartCount = Enum.GetValues(typeof(PosePart)).Length;

        /// <summary>
        /// Расстояние от кисти до кончика оружия, по которому дуга кончика переводится в направление.
        /// </summary>
        /// <remarks>Длина клинка катаны от точки хвата до кончика: по ней авторятся дуги кончика ударов.</remarks>
        public const float WEAPON_TIP_DISTANCE = 1.469f;

        /// <summary>Самый короткий импульс волны: короче него рывок схлопнулся бы в скачок за кадр.</summary>
        public const float MIN_PULSE_SHARE = 0.01f;

        private const float MIN_DIRECTION_LENGTH = 1e-4f;

        /// <param name="phaseShare">Доля фазы от нуля до единицы.</param>
        /// <param name="samples">По индексу части; части, которых в фазе нет, остаются не поставленными.</param>
        public static void Sample(PoseTrackPhase phase, float phaseShare, PosePartSample[] samples)
        {
            Sample(phase, phaseShare, new PoseCycleTime(phaseShare, phaseShare), samples);
        }

        public static void Sample(PoseTrackPhase phase, float phaseShare, in PoseCycleTime clocks, PosePartSample[] samples)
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

        public static void Blend(PosePartSample[] first, PosePartSample[] second, float share, PosePartSample[] output)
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
                    blend >= 1f ? to.Space : from.Space,
                    math.lerp(from.Point, to.Point, blend),
                    math.lerp(from.LeanDegrees, to.LeanDegrees, blend),
                    math.lerp(from.TwistDegrees, to.TwistDegrees, blend),
                    length >= MIN_DIRECTION_LENGTH ? direction / length : math.up(),
                    math.lerp(from.WeaponRollDegrees, to.WeaponRollDegrees, blend),
                    math.lerp(from.HeightShare, to.HeightShare, blend),
                    blend >= 1f ? to.HasReachLimit : from.HasReachLimit,
                    blend >= 1f ? to.KeepsWalkerStance : from.KeepsWalkerStance,
                    blend >= 1f ? to.Motion : from.Motion,
                    math.lerp(from.WorldPointAddition, to.WorldPointAddition, blend),
                    math.lerp(from.WorldLegsAddition, to.WorldLegsAddition, blend),
                    math.lerp(from.PartWeight, to.PartWeight, blend),
                    PosePartGeometry.Blend(from.Geometry, to.Geometry, blend),
                    pointShare: math.lerp(from.PointShare, to.PointShare, blend),
                    fromPoint: math.lerp(from.FromPoint, to.FromPoint, blend),
                    fromPointContribution: math.lerp(from.FromPointContribution, to.FromPointContribution, blend)
                );
            }
        }

        /// <param name="pulseShare">Доля периода под импульсом; другим волнам не нужна.</param>
        public static float WaveAt(PoseCycleClock clock, PoseCycleWave wave, float frequency, float offset, float pulseShare, in PoseCycleTime clocks)
        {
            float turns = clocks.Of(clock) * frequency + offset;

            return wave switch
            {
                PoseCycleWave.Cosine => math.cos(2f * math.PI * turns),
                PoseCycleWave.Pulse => PulseAt(turns, pulseShare),
                _ => math.sin(2f * math.PI * turns)
            };
        }

        /// <remarks>Синусоида сжата в начало периода: положительная полуволна — рывок, отрицательная — откат, дальше покой.</remarks>
        private static float PulseAt(float turns, float pulseShare)
        {
            float share = math.max(pulseShare, MIN_PULSE_SHARE);
            float periodShare = turns - math.floor(turns);

            return periodShare < share ? math.sin(2f * math.PI * periodShare / share) : 0f;
        }

        public static float ProgressOf(PoseProgress progress, PoseTrackPhase phase, float phaseShare, in PoseCycleTime clocks)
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
                _ => MotionCurve.Eased(MotionCurve.MovingShare(share, phase.HoldShare), phase.Ease)
            };
        }

        private static PosePartSample SampleOf(PosePartMotion motion, PoseTrackPhase phase, float phaseShare, in PoseCycleTime clocks)
        {
            PosePartKey from = motion.From;
            PosePartKey to = motion.To;
            float pointShare = phase.IsCycle ? 0f : ProgressOf(motion.PointProgress, phase, phaseShare, clocks);
            float angleShare = phase.IsCycle ? 0f : ProgressOf(motion.AngleProgress, phase, phaseShare, clocks);
            float3 point = phase.IsCycle ? (float3)from.Point : MotionCurve.Arc(from.Point, to.Point, motion.Arc, pointShare);
            float lean = phase.IsCycle ? from.LeanDegrees : math.lerp(from.LeanDegrees, to.LeanDegrees, angleShare);
            float twist = phase.IsCycle ? from.TwistDegrees : math.lerp(from.TwistDegrees, to.TwistDegrees, angleShare);
            float3 worldPoint = float3.zero;
            float3 worldLegs = float3.zero;

            foreach (PosePointCycle cycle in motion.PointCycles)
            {
                if (cycle == null)
                    continue;

                float wave = WaveAt(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, cycle.PulseShare, clocks);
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

                float wave = WaveAt(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, cycle.PulseShare, clocks);
                float addition = (wave >= 0f ? cycle.PositiveAmplitude : cycle.NegativeAmplitude) * wave;

                if (cycle.Channel == PoseAngleChannel.Twist)
                    twist += addition;
                else
                    lean += addition;
            }

            return new PosePartSample(
                motion.Space,
                point,
                lean,
                twist,
                phase.IsCycle ? (float3)from.WeaponDirection : WeaponDirectionOf(motion, point, pointShare),
                math.lerp(from.WeaponRollDegrees, to.WeaponRollDegrees, angleShare),
                math.lerp(from.HeightShare, to.HeightShare, pointShare),
                motion.HasReachLimit,
                motion.KeepsWalkerStance,
                motion,
                worldPoint,
                worldLegs,
                pointShare: pointShare,
                fromPoint: from.Point
            );
        }

        private static float3 WeaponDirectionOf(PosePartMotion motion, float3 point, float share)
        {
            float3 fromTip = (float3)motion.From.Point + (float3)motion.From.WeaponDirection * WEAPON_TIP_DISTANCE;
            float3 toTip = (float3)motion.To.Point + (float3)motion.To.WeaponDirection * WEAPON_TIP_DISTANCE;
            float3 weapon = MotionCurve.Arc(fromTip, toTip, motion.TipArc, share) - point;
            float length = math.length(weapon);

            return length < MIN_DIRECTION_LENGTH ? math.up() : weapon / length;
        }
    }
}

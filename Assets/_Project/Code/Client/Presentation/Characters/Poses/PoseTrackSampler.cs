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

            float share = phase.IsCycle ? 0f : MotionCurve.Eased(MotionCurve.MovingShare(phaseShare, phase.HoldShare), phase.Ease);

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion != null)
                    samples[(int)motion.Part] = SampleOf(motion, share, clocks, phase.IsCycle);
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
                    PosePartGeometry.Blend(from.Geometry, to.Geometry, blend)
                );
            }
        }

        public static float WaveAt(PoseCycleClock clock, PoseCycleWave wave, float frequency, float offset, in PoseCycleTime clocks)
        {
            float angle = 2f * math.PI * (clocks.Of(clock) * frequency + offset);

            return wave == PoseCycleWave.Cosine ? math.cos(angle) : math.sin(angle);
        }

        private static PosePartSample SampleOf(PosePartMotion motion, float share, in PoseCycleTime clocks, bool isCycle)
        {
            PosePartKey from = motion.From;
            PosePartKey to = motion.To;
            float3 point = isCycle ? (float3)from.Point : MotionCurve.Arc(from.Point, to.Point, motion.Arc, share);
            float lean = isCycle ? from.LeanDegrees : math.lerp(from.LeanDegrees, to.LeanDegrees, share);
            float twist = isCycle ? from.TwistDegrees : math.lerp(from.TwistDegrees, to.TwistDegrees, share);
            float3 worldPoint = float3.zero;
            float3 worldLegs = float3.zero;

            foreach (PosePointCycle cycle in motion.PointCycles)
            {
                if (cycle == null)
                    continue;

                float wave = WaveAt(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, clocks);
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

                float wave = WaveAt(cycle.Clock, cycle.Wave, cycle.Frequency, cycle.Offset, clocks);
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
                isCycle ? (float3)from.WeaponDirection : WeaponDirectionOf(motion, point, share),
                math.lerp(from.WeaponRollDegrees, to.WeaponRollDegrees, share),
                math.lerp(from.HeightShare, to.HeightShare, share),
                motion.HasReachLimit,
                motion.KeepsWalkerStance,
                motion,
                worldPoint,
                worldLegs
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

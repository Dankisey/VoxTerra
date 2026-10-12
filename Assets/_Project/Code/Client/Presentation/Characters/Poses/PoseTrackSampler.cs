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
            Array.Clear(samples, 0, samples.Length);

            if (phase == null)
                return;

            float share = MotionCurve.Eased(MotionCurve.MovingShare(phaseShare, phase.HoldShare), phase.Ease);

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion != null)
                    samples[(int)motion.Part] = SampleOf(motion, share);
            }
        }

        private static PosePartSample SampleOf(PosePartMotion motion, float share)
        {
            PosePartKey from = motion.From;
            PosePartKey to = motion.To;
            float3 point = MotionCurve.Arc(from.Point, to.Point, motion.Arc, share);

            return new PosePartSample(
                motion.Space,
                point,
                math.lerp(from.LeanDegrees, to.LeanDegrees, share),
                math.lerp(from.TwistDegrees, to.TwistDegrees, share),
                WeaponDirectionOf(motion, point, share),
                math.lerp(from.WeaponRollDegrees, to.WeaponRollDegrees, share),
                math.lerp(from.HeightShare, to.HeightShare, share),
                motion.HasReachLimit,
                motion.KeepsWalkerStance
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

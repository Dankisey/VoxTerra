using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Считает позу удара по фазе и доле внутри неё. Чистая функция без Unity-объектов.</summary>
    /// <remarks>
    /// Кодом, а не клипом: клип интерполирует углы суставов, и клинок уходил вбок и сквозь голову.
    /// Здесь траектория задана в каждом тике и проверяется тестом целиком. Кисть и кончик клинка
    /// ведутся своими дугами, а направление клинка выводится из них — теми же словами, какими рисунок
    /// оценивают глазами.
    /// </remarks>
    public static class StrikeMotion
    {
        /// <summary>Длина клинка от точки хвата до кончика. Ею дуга кончика переводится в направление.</summary>
        public const float BLADE_LENGTH = 1.469f;

        /// <summary>Сколько точек клинка проверяется на заход в тело.</summary>
        public const int BLADE_STEPS = 14;

        private const float MIN_BLADE_LENGTH = 1e-4f;
        private const float NO_HOLD = 0f;
        private const float WHOLE_PHASE = 1f;

        /// <summary>Поза удара на доле <paramref name="t"/> указанной фазы.</summary>
        /// <remarks>Ведомую ногу и вторую кисть проставляет этот вход: фаза про них не знает.</remarks>
        public static StrikeSample Evaluate(StrikeMotionData motion, CombatActionPhase phase, float t)
        {
            StrikeSample sample = EvaluatePhase(PhaseOf(motion, phase), t);

            return motion == null ? sample : sample.WithMotion(motion.FootSide, motion.UsesOffHand);
        }

        /// <summary>Фаза удара, из которой берётся движение. Неизвестная считается фиксацией.</summary>
        public static StrikePhaseMotion PhaseOf(StrikeMotionData motion, CombatActionPhase phase)
        {
            if (motion == null)
                return null;

            switch (phase)
            {
                case CombatActionPhase.Windup:
                    return motion.Windup;

                case CombatActionPhase.Active:
                    return motion.Active;

                case CombatActionPhase.Recovery:
                    return motion.Recovery;

                default:
                    return motion.Finish;
            }
        }

        public static StrikeSample EvaluatePhase(StrikePhaseMotion phase, float t)
        {
            if (phase == null)
                return new StrikeSample(float3.zero, math.up(), 0f, 0f, 0f, 0f);

            float s = MotionCurve.Eased(MovingShareOf(phase, t), phase.Ease);

            float3 fromHand = phase.From.Hand;
            float3 toHand = phase.To.Hand;
            float3 fromTip = fromHand + (float3)phase.From.BladeDirection * BLADE_LENGTH;
            float3 toTip = toHand + (float3)phase.To.BladeDirection * BLADE_LENGTH;

            float3 hand = MotionCurve.Arc(fromHand, toHand, phase.HandArc, s);
            float3 tip = MotionCurve.Arc(fromTip, toTip, phase.TipArc, s);
            float3 foot = MotionCurve.Arc(phase.FootFrom, phase.FootTo, phase.FootArc, s);
            float3 offHand = MotionCurve.Arc(phase.From.OffHand, phase.To.OffHand, phase.OffHandArc, s);
            float3 blade = tip - hand;
            float length = math.length(blade);
            float3 direction = length < MIN_BLADE_LENGTH ? math.up() : blade / length;

            return new StrikeSample(
                hand,
                direction,
                math.lerp(phase.From.BladeRollDegrees, phase.To.BladeRollDegrees, s),
                math.lerp(phase.From.LeanDegrees, phase.To.LeanDegrees, s),
                math.lerp(phase.From.TwistDegrees, phase.To.TwistDegrees, s),
                math.lerp(phase.From.HeadPitchDegrees, phase.To.HeadPitchDegrees, s),
                foot,
                StrikeFootSide.None,
                math.lerp(phase.FootPitchFromDegrees, phase.FootPitchToDegrees, s),
                offHand
            );
        }

        /// <summary>Кончик клинка для позы. Им же меряется досягаемость удара.</summary>
        public static float3 TipOf(in StrikeSample sample)
        {
            return sample.Hand + sample.BladeDirection * BLADE_LENGTH;
        }

        /// <summary>Насколько глубоко кисти или клинок заходят в тело на этой позе. Ноль — чисто.</summary>
        /// <param name="withBlade">
        /// У телесной позы клинок в ножнах: отрезка на экране нет, и запрещать по нему точки кисти значит
        /// запрещать законные позы.
        /// </param>
        public static float BodyPenetration(in StrikeSample sample, float scale, bool withBlade = true)
        {
            float hand = CharacterBodyVolume.Penetration(sample.Hand, CharacterBodyVolume.HAND_MARGIN, scale);

            // Свободная кисть проверяется, только пока её ведёт поза: иначе её точка в позе ничего не значит.
            if (sample.UsesOffHand)
            {
                float offHand = CharacterBodyVolume.Penetration(sample.OffHand, CharacterBodyVolume.HAND_MARGIN, scale);
                hand = math.max(hand, offHand);
            }

            if (withBlade == false)
                return hand;

            // Весь отрезок, а не концы: сквозь голову проходила середина клинка.
            float blade = CharacterBodyVolume.SegmentPenetration(
                sample.Hand,
                TipOf(sample),
                CharacterBodyVolume.BLADE_MARGIN,
                scale,
                BLADE_STEPS
            );

            return math.max(hand, blade);
        }

        /// <summary>Поворот оружия в осях персонажа по направлению клинка и крену.</summary>
        /// <remarks>Модель смотрит вверх по своей Y; крен вокруг клинка разворачивает лезвие, иначе катана резала бы плашмя.</remarks>
        public static quaternion WeaponRotation(in StrikeSample sample)
        {
            Quaternion aim = Quaternion.FromToRotation(Vector3.up, sample.BladeDirection);
            Quaternion roll = Quaternion.AngleAxis(sample.BladeRoll, sample.BladeDirection);

            return roll * aim;
        }

        /// <summary>Доля фазы, пройденная движением: сначала поза стоит <see cref="StrikePhaseMotion.HoldShare"/>.</summary>
        private static float MovingShareOf(StrikePhaseMotion phase, float t)
        {
            float hold = phase.HoldShare;

            if (hold <= NO_HOLD)
                return math.saturate(t);

            return math.saturate((t - hold) / (WHOLE_PHASE - hold));
        }
    }
}

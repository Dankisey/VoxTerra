using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Считает позу натяжения по фазе и доле внутри неё. Чистая функция без Unity-объектов.</summary>
    /// <remarks>
    /// Поза авторится горизонтальной: питч взгляда в движение не входит, поэтому
    /// <see cref="WithAimPitch"/> доворачивает её вокруг плеч, и лук смотрит туда же, куда прицел.
    /// </remarks>
    public static class BowMotion
    {
        /// <summary>Высота, вокруг которой поза доворачивается за наклоном взгляда: уровень плеч арматуры.</summary>
        public const float AIM_PIVOT_HEIGHT = 1.125f;

        /// <summary>Ближе этого кисти считаются сомкнутыми, и лук смотрит вперёд.</summary>
        private const float LOOSE_STRING_LENGTH = 0.2f;

        /// <summary>Дальше этого лук развёрнут на тянущую кисть целиком.</summary>
        private const float FULL_DRAW_LENGTH = 0.5f;

        private const float MIN_DIRECTION_LENGTH = 1e-8f;
        private const float MIN_AXIS_LENGTH = 1e-4f;
        private const float MIN_AIM_PITCH = 1e-4f;

        private static readonly float3 Ahead = new float3(0f, 0f, 1f);

        public static BowSample Evaluate(BowMotionData motion, CombatActionPhase phase, float t)
        {
            return EvaluatePhase(PhaseOf(motion, phase), t);
        }

        /// <summary>Фаза выстрела, из которой берётся движение. Неизвестная считается отходом.</summary>
        public static BowPhaseMotion PhaseOf(BowMotionData motion, CombatActionPhase phase)
        {
            if (motion == null)
                return null;

            switch (phase)
            {
                case CombatActionPhase.Draw:
                    return motion.Draw;

                case CombatActionPhase.Hold:
                    return motion.Hold;

                case CombatActionPhase.Release:
                    return motion.Release;

                default:
                    return motion.Recovery;
            }
        }

        public static BowSample EvaluatePhase(BowPhaseMotion phase, float t)
        {
            if (phase == null)
                return new BowSample(float3.zero, float3.zero, math.up(), 0f, 0f, 0f, 0f);

            float s = MotionCurve.Eased(math.saturate(t), phase.Ease);
            float3 bowUp = math.lerp((float3)phase.From.BowUp, (float3)phase.To.BowUp, s);
            float length = math.length(bowUp);

            return new BowSample(
                MotionCurve.Arc(phase.From.BowHand, phase.To.BowHand, phase.BowHandArc, s),
                MotionCurve.Arc(phase.From.StringHand, phase.To.StringHand, phase.StringHandArc, s),
                length < MIN_AXIS_LENGTH ? math.up() : bowUp / length,
                math.lerp(phase.From.BowRollDegrees, phase.To.BowRollDegrees, s),
                math.lerp(phase.From.LeanDegrees, phase.To.LeanDegrees, s),
                math.lerp(phase.From.TwistDegrees, phase.To.TwistDegrees, s),
                math.lerp(phase.From.HeadPitchDegrees, phase.To.HeadPitchDegrees, s)
            );
        }

        /// <summary>Доворачивает позу за наклоном взгляда вокруг плеч.</summary>
        /// <param name="pitch">Наклон взгляда в радианах: положительный смотрит вниз.</param>
        /// <param name="scale">Масштаб персонажа: у мелкого и плечи ниже.</param>
        public static BowSample WithAimPitch(in BowSample sample, float pitch, float scale)
        {
            if (math.abs(pitch) < MIN_AIM_PITCH)
                return sample;

            float3 pivot = new float3(0f, AIM_PIVOT_HEIGHT * scale, 0f);
            quaternion rotation = quaternion.RotateX(pitch);

            return new BowSample(
                pivot + math.mul(rotation, sample.BowHand - pivot),
                pivot + math.mul(rotation, sample.StringHand - pivot),
                math.mul(rotation, sample.BowUp),
                sample.BowRoll,
                sample.Lean,
                sample.Twist,
                sample.HeadPitch
            );
        }

        /// <summary>Куда смотрит плоскость лука: чем сильнее натянута тетива, тем сильнее он довёрнут на тянущую кисть.</summary>
        /// <remarks>
        /// Тетиву тянут в плоскости лука. Но в стойке кисти рядом, и короткий вектор между ними смотрит
        /// куда угодно — поэтому доворот растёт с расстоянием между кистями.
        /// </remarks>
        public static float3 AimDirection(in BowSample sample)
        {
            float3 up = sample.BowUp;
            float3 ahead = InPlane(Ahead, up);
            float3 pull = sample.BowHand - sample.StringHand;
            float3 toHand = InPlane(pull, up);

            if (math.lengthsq(toHand) < MIN_DIRECTION_LENGTH)
                return ahead;

            float turn = math.saturate((math.length(pull) - LOOSE_STRING_LENGTH) / (FULL_DRAW_LENGTH - LOOSE_STRING_LENGTH));

            return math.normalize(math.lerp(ahead, toHand, turn));
        }

        /// <summary>Поворот лука в осях персонажа: длинная ось модели вверх, Z вдоль выстрела.</summary>
        public static quaternion WeaponRotation(in BowSample sample)
        {
            float3 aim = AimDirection(sample);
            quaternion look = quaternion.LookRotationSafe(aim, sample.BowUp);

            return math.mul(quaternion.AxisAngle(aim, math.radians(sample.BowRoll)), look);
        }

        /// <summary>Насколько глубоко кисти заходят в тело на этой позе. Ноль — чисто.</summary>
        public static float BodyPenetration(in BowSample sample, float scale)
        {
            float bowHand = CharacterBodyVolume.Penetration(sample.BowHand, CharacterBodyVolume.HAND_MARGIN, scale);
            float stringHand = CharacterBodyVolume.Penetration(ArrowNock(sample), CharacterBodyVolume.HAND_MARGIN, scale);

            return math.max(bowHand, stringHand);
        }

        /// <summary>Расстояние между кистями — натяжение на экране, а не сила выстрела: её считает симуляция.</summary>
        public static float DrawLength(in BowSample sample)
        {
            return math.distance(sample.BowHand, sample.StringHand);
        }

        /// <summary>Хвост стрелы и фактическая точка тянущей кисти.</summary>
        /// <remarks>
        /// Авторская точка задаёт длину и сторону натяжения, а стрела обязана проходить через середину
        /// лука: хвост строится назад от кисти с луком по линии выстрела, и кисть ставится сюда.
        /// </remarks>
        public static float3 ArrowNock(in BowSample sample)
        {
            return sample.BowHand - AimDirection(sample) * DrawLength(sample);
        }

        /// <summary>Составляющая вектора в плоскости, перпендикулярной длинной оси лука.</summary>
        private static float3 InPlane(float3 direction, float3 up)
        {
            float3 flattened = direction - up * math.dot(direction, up);

            return math.lengthsq(flattened) < MIN_DIRECTION_LENGTH ? Ahead : math.normalize(flattened);
        }
    }
}

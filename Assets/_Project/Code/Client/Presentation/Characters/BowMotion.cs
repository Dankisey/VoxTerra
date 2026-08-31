using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Поза лука на заданной доле фазы: обе кисти, ось лука и корпус.</summary>
    public readonly struct BowSample
    {
        public readonly float3 BowHand;
        public readonly float3 StringHand;
        public readonly float3 BowUp;
        public readonly float BowRoll;
        public readonly float Lean;
        public readonly float Twist;
        public readonly float HeadPitch;

        public BowSample(
            float3 bowHand,
            float3 stringHand,
            float3 bowUp,
            float bowRoll,
            float lean,
            float twist,
            float headPitch)
        {
            BowHand = bowHand;
            StringHand = stringHand;
            BowUp = bowUp;
            BowRoll = bowRoll;
            Lean = lean;
            Twist = twist;
            HeadPitch = headPitch;
        }
    }

    /// <summary>
    /// Считает позу натяжения по фазе и доле внутри неё. Чистая функция без Unity-объектов.
    /// </summary>
    /// <remarks>
    /// Причина та же, по которой кодом считаются удары катаны (см. <see cref="StrikeMotion"/>):
    /// поза обязана быть чистой функцией от номера тика, иначе она не переживёт откат
    /// предсказания и не проверится тестом целиком.
    ///
    /// <b>Наклон взгляда входит в позу отдельным шагом.</b> Курс тела в бою и так равен
    /// курсу камеры, а вот питч в движение не входит вовсе: по вертикали персонаж не ходит.
    /// Поэтому поза авторится горизонтальной, а <see cref="WithAimPitch"/> доворачивает её
    /// вокруг груди — так лук и стрела смотрят туда же, куда прицел.
    /// </remarks>
    public static class BowMotion
    {
        /// <summary>Высота, вокруг которой поза доворачивается за наклоном взгляда.</summary>
        /// <remarks>
        /// Это уровень плеч арматуры: вокруг него человек и поворачивает корпус, целясь
        /// вверх или вниз. Возьми мы ступни — кисти уезжали бы вбок вместе с радиусом.
        /// </remarks>
        public const float AIM_PIVOT_HEIGHT = 1.125f;

        /// <summary>Ближе этого кисти считаются сомкнутыми, и лук смотрит вперёд.</summary>
        private const float LOOSE_STRING_LENGTH = 0.2f;

        /// <summary>Дальше этого лук развёрнут на тянущую кисть целиком.</summary>
        private const float FULL_DRAW_LENGTH = 0.5f;

        private const float MIN_DIRECTION_LENGTH = 1e-8f;

        /// <summary>Поза на доле <paramref name="t"/> указанной фазы.</summary>
        public static BowSample Evaluate(BowMotionData motion, CombatActionPhase phase, float t)
        {
            return EvaluatePhase(PhaseOf(motion, phase), t);
        }

        /// <summary>Фаза выстрела, из которой берётся движение. Неизвестная считается отходом.</summary>
        public static BowPhaseMotion PhaseOf(BowMotionData motion, CombatActionPhase phase)
        {
            if (motion == null)
                return null;

            if (phase == CombatActionPhase.Draw)
                return motion.Draw;

            if (phase == CombatActionPhase.Hold)
                return motion.Hold;

            if (phase == CombatActionPhase.Release)
                return motion.Release;

            return motion.Recovery;
        }

        /// <summary>Поза на доле <paramref name="t"/> одной фазы.</summary>
        public static BowSample EvaluatePhase(BowPhaseMotion phase, float t)
        {
            if (phase == null)
                return new BowSample(float3.zero, float3.zero, math.up(), 0f, 0f, 0f, 0f);

            float s = Eased(math.saturate(t), phase.Ease);
            float3 bowUp = math.lerp((float3)phase.From.BowUp, (float3)phase.To.BowUp, s);
            float length = math.length(bowUp);

            return new BowSample(
                StrikeMotion.Arc(phase.From.BowHand, phase.To.BowHand, phase.BowHandArc, s),
                StrikeMotion.Arc(phase.From.StringHand, phase.To.StringHand, phase.StringHandArc, s),
                length < 1e-4f ? math.up() : bowUp / length,
                math.lerp(phase.From.BowRollDegrees, phase.To.BowRollDegrees, s),
                math.lerp(phase.From.LeanDegrees, phase.To.LeanDegrees, s),
                math.lerp(phase.From.TwistDegrees, phase.To.TwistDegrees, s),
                math.lerp(phase.From.HeadPitchDegrees, phase.To.HeadPitchDegrees, s));
        }

        /// <summary>
        /// Доворачивает позу за наклоном взгляда вокруг плеч.
        /// </summary>
        /// <param name="pitch">Наклон взгляда в радианах: положительный смотрит вниз.</param>
        /// <param name="scale">Масштаб персонажа: у мелкого и плечи ниже.</param>
        public static BowSample WithAimPitch(in BowSample sample, float pitch, float scale)
        {
            if (math.abs(pitch) < 1e-4f)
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
                sample.HeadPitch);
        }

        /// <summary>
        /// Куда смотрит плоскость лука: чем сильнее натянута тетива, тем сильнее лук
        /// довёрнут на тянущую кисть.
        /// </summary>
        /// <remarks>
        /// Довороту есть простая причина: тетиву тянут <b>в плоскости лука</b>, и лук,
        /// стоящий поперёк этой линии, читается как приклеенный к кисти. Считать направление
        /// прямо по линии между кистями во всех позах нельзя: в стойке кисти рядом,
        /// и короткий вектор между ними смотрит куда угодно, чаще всего вбок.
        ///
        /// Поэтому доля доворота растёт вместе с расстоянием между кистями: сомкнутые кисти
        /// оставляют лук смотреть вперёд, полный натяг разворачивает его на кисть целиком.
        /// Составляющая вдоль длинной оси убирается — вокруг неё лук вращать нечем.
        /// </remarks>
        public static float3 AimDirection(in BowSample sample)
        {
            float3 up = sample.BowUp;
            float3 ahead = InPlane(new float3(0f, 0f, 1f), up);
            float3 pull = sample.BowHand - sample.StringHand;
            float3 toHand = InPlane(pull, up);

            if (math.lengthsq(toHand) < MIN_DIRECTION_LENGTH)
                return ahead;

            float turn = math.saturate(
                (math.length(pull) - LOOSE_STRING_LENGTH) / (FULL_DRAW_LENGTH - LOOSE_STRING_LENGTH));

            return math.normalize(math.lerp(ahead, toHand, turn));
        }

        /// <summary>Поворот лука в осях персонажа: длинная ось модели идёт вверх, ось Z — вдоль выстрела.</summary>
        public static quaternion WeaponRotation(in BowSample sample)
        {
            float3 aim = AimDirection(sample);
            quaternion look = quaternion.LookRotationSafe(aim, sample.BowUp);

            return math.mul(quaternion.AxisAngle(aim, math.radians(sample.BowRoll)), look);
        }

        /// <summary>Насколько глубоко кисти заходят в тело на этой позе. Ноль — чисто.</summary>
        public static float BodyPenetration(in BowSample sample, float scale)
        {
            return math.max(
                CharacterBodyVolume.Penetration(sample.BowHand, CharacterBodyVolume.HAND_MARGIN, scale),
                CharacterBodyVolume.Penetration(ArrowNock(sample), CharacterBodyVolume.HAND_MARGIN, scale));
        }

        /// <summary>Насколько натянута тетива: расстояние между кистями.</summary>
        /// <remarks>
        /// Число рисунка, а не силы выстрела: урон и скорость стрелы считает симуляция
        /// по своим тикам натяжения. Здесь оно нужно тесту, чтобы проверить, что натяжение
        /// на экране действительно растёт, а на выпуске схлопывается.
        /// </remarks>
        public static float DrawLength(in BowSample sample)
        {
            return math.distance(sample.BowHand, sample.StringHand);
        }

        /// <summary>Хвост стрелы и фактическая точка тянущей кисти.</summary>
        /// <remarks>
        /// Авторская <see cref="BowSample.StringHand"/> задаёт длину и сторону натяжения,
        /// но сама стрела обязана проходить через середину лука. Поэтому хвост строится
        /// назад от кисти с луком по линии выстрела. Кисть затем ставится именно сюда:
        /// стрела владеет линией, а не вращается независимо внутри неподвижной кисти.
        /// </remarks>
        public static float3 ArrowNock(in BowSample sample)
        {
            return sample.BowHand - AimDirection(sample) * DrawLength(sample);
        }

        /// <summary>Составляющая вектора в плоскости, перпендикулярной длинной оси лука.</summary>
        private static float3 InPlane(float3 direction, float3 up)
        {
            float3 flattened = direction - up * math.dot(direction, up);

            return math.lengthsq(flattened) < MIN_DIRECTION_LENGTH ? new float3(0f, 0f, 1f) : math.normalize(flattened);
        }

        private static float Eased(float t, float ease)
        {
            return math.abs(ease - 1f) < 1e-3f ? t : math.pow(t, ease);
        }
    }
}

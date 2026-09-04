using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Поза удара на заданной доле фазы: кисть, направление клинка и корпус.</summary>
    public readonly struct StrikeSample
    {
        public readonly float3 Hand;
        public readonly float3 BladeDirection;
        public readonly float BladeRoll;
        public readonly float Lean;
        public readonly float Twist;
        public readonly float HeadPitch;

        /// <summary>Точка ведомой стопы в осях персонажа. Значима только вместе со стороной.</summary>
        public readonly float3 Foot;

        /// <summary>Какую стопу забирает поза. <see cref="StrikeFootSide.None"/> — ни одной.</summary>
        public readonly StrikeFootSide FootSide;

        /// <summary>Точка свободной кисти. Значима только вместе с <see cref="UsesOffHand"/>.</summary>
        public readonly float3 OffHand;

        /// <summary>Ведёт ли поза вторую кисть. Ударам оружия она не нужна, жесту двумя руками — да.</summary>
        public readonly bool UsesOffHand;

        /// <summary>Наклон ведомой стопы в градусах: плюс — носок вниз, минус — носок на себя.</summary>
        /// <remarks>
        /// Знак тот же, что у шагателя (<c>PushOffPitchDegrees</c>), чтобы одно и то же число
        /// значило одно и то же в обоих слоях. Пинок бьёт пяткой и подошвой, а не подъёмом,
        /// и без этого угла нога выглядит как удар по мячу.
        /// </remarks>
        public readonly float FootPitchDegrees;

        public StrikeSample(
            float3 hand,
            float3 bladeDirection,
            float bladeRoll,
            float lean,
            float twist,
            float headPitch)
            : this(hand, bladeDirection, bladeRoll, lean, twist, headPitch, float3.zero, StrikeFootSide.None)
        {
        }

        public StrikeSample(
            float3 hand,
            float3 bladeDirection,
            float bladeRoll,
            float lean,
            float twist,
            float headPitch,
            float3 foot,
            StrikeFootSide footSide,
            float footPitchDegrees = 0f,
            float3 offHand = default(float3),
            bool usesOffHand = false)
        {
            Hand = hand;
            BladeDirection = bladeDirection;
            BladeRoll = bladeRoll;
            Lean = lean;
            Twist = twist;
            HeadPitch = headPitch;
            Foot = foot;
            FootSide = footSide;
            FootPitchDegrees = footPitchDegrees;
            OffHand = offHand;
            UsesOffHand = usesOffHand;
        }

        /// <summary>Та же поза с признаками всего движения: ведомая нога и вторая кисть.</summary>
        /// <remarks>
        /// Оба признака принадлежат движению целиком, а не отдельной фазе: нога, сменившаяся
        /// посреди пинка, и рука, появившаяся посреди жеста, — это ошибки авторинга, и запретить
        /// их проще всего тем, что фаза про них не знает вовсе.
        /// </remarks>
        public StrikeSample WithMotion(StrikeFootSide side, bool usesOffHand)
        {
            return new StrikeSample(
                Hand,
                BladeDirection,
                BladeRoll,
                Lean,
                Twist,
                HeadPitch,
                Foot,
                side,
                FootPitchDegrees,
                OffHand,
                usesOffHand);
        }
    }

    /// <summary>
    /// Считает позу удара по фазе и доле внутри неё. Чистая функция без Unity-объектов.
    /// </summary>
    /// <remarks>
    /// <b>Почему удары считаются кодом, а не играются клипами.</b> Клип задаёт позу только
    /// в ключевых кадрах, а между ними Unity интерполирует <b>углы суставов</b>. Траектория
    /// клинка при этом получается какая получится: он уходил вбок, проворачивался в чужой
    /// плоскости и проходил сквозь голову — и лечилось это только доставлением ключей
    /// по одному вслед за замером. Здесь траектория задана в каждом тике и является чистой
    /// функцией, поэтому проверяется тестом на всю длину, а не глазами.
    ///
    /// Та же причина, по которой процедурной сделана локомоция (см. <c>.claude/decisions.md</c>):
    /// у персонажа плавающие кисти без локтя, и «поставить кисть» здесь — это присвоить
    /// позицию кубику, а не решать задачу обратной кинематики.
    ///
    /// <b>Кисть и кончик ведутся по своим дугам.</b> Направление клинка выводится из них
    /// двоих, а не задаётся углом: так рисунок описывается теми же словами, какими его
    /// оценивают глазами — «клинок идёт отсюда сюда вот такой дугой».
    /// </remarks>
    public static class StrikeMotion
    {
        /// <summary>Длина клинка от точки хвата до кончика. Ею дуга кончика переводится в направление.</summary>
        public const float BLADE_LENGTH = 1.469f;

        /// <summary>Сколько точек клинка проверяется на заход в тело.</summary>
        public const int BLADE_STEPS = 14;

        /// <summary>Поза удара на доле <paramref name="t"/> указанной фазы.</summary>
        /// <remarks>
        /// Сторону ведомой ноги проставляет именно этот вход: она принадлежит всему движению,
        /// и отдельно взятая фаза про неё не знает. Поэтому <see cref="EvaluatePhase"/> всегда
        /// отдаёт позу без ноги — точку она считает, а забирать ли стопу, решают здесь.
        /// </remarks>
        public static StrikeSample Evaluate(StrikeMotionData motion, CombatActionPhase phase, float t)
        {
            StrikeSample sample = EvaluatePhase(PhaseOf(motion, phase), t);

            return motion == null ? sample : sample.WithMotion(motion.FootSide, motion.UsesOffHand);
        }

        /// <summary>Фаза удара, из которой берётся движение. Неизвестная считается отходом.</summary>
        public static StrikePhaseMotion PhaseOf(StrikeMotionData motion, CombatActionPhase phase)
        {
            if (motion == null)
                return null;

            if (phase == CombatActionPhase.Windup)
                return motion.Windup;

            if (phase == CombatActionPhase.Active)
                return motion.Active;

            if (phase == CombatActionPhase.Recovery)
                return motion.Recovery;

            return motion.Finish;
        }

        /// <summary>Поза на доле <paramref name="t"/> одной фазы.</summary>
        public static StrikeSample EvaluatePhase(StrikePhaseMotion phase, float t)
        {
            if (phase == null)
                return new StrikeSample(float3.zero, math.up(), 0f, 0f, 0f, 0f);

            float hold = phase.HoldShare;
            float moving = hold <= 0f ? math.saturate(t) : math.saturate((t - hold) / (1f - hold));
            float s = Eased(moving, phase.Ease);

            float3 fromHand = phase.From.Hand;
            float3 toHand = phase.To.Hand;
            float3 fromTip = fromHand + (float3)phase.From.BladeDirection * BLADE_LENGTH;
            float3 toTip = toHand + (float3)phase.To.BladeDirection * BLADE_LENGTH;

            float3 hand = Arc(fromHand, toHand, phase.HandArc, s);
            float3 tip = Arc(fromTip, toTip, phase.TipArc, s);
            float3 foot = Arc(phase.FootFrom, phase.FootTo, phase.FootArc, s);
            float3 blade = tip - hand;
            float length = math.length(blade);

            float3 direction = length < 1e-4f ? math.up() : blade / length;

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
                Arc(phase.From.OffHand, phase.To.OffHand, phase.OffHandArc, s));
        }

        /// <summary>Кончик клинка для позы. Им же меряется досягаемость удара.</summary>
        public static float3 TipOf(in StrikeSample sample)
        {
            return sample.Hand + sample.BladeDirection * BLADE_LENGTH;
        }

        /// <summary>
        /// Насколько глубоко кисть или клинок заходят в тело на этой позе. Ноль — чисто.
        /// </summary>
        /// <remarks>
        /// Проверяется и кисть, и весь отрезок клинка: сквозь голову проходила именно
        /// середина клинка, а концы при этом были снаружи.
        /// </remarks>
        public static float BodyPenetration(in StrikeSample sample, float scale)
        {
            return BodyPenetration(sample, scale, true);
        }

        /// <summary>То же, но клинок можно не считать: у телесной позы он лежит в ножнах.</summary>
        /// <remarks>
        /// Направление клинка в такой позе всё равно задано — им рисуется оружие, если оно
        /// вдруг окажется в руке, — но на экране отрезка нет, и запрещать по нему точки кисти
        /// значит запрещать законные позы: рука с пустой кистью проходит там, где не прошёл бы
        /// полутораметровый клинок.
        /// </remarks>
        public static float BodyPenetration(in StrikeSample sample, float scale, bool withBlade)
        {
            float hand = CharacterBodyVolume.Penetration(sample.Hand, CharacterBodyVolume.HAND_MARGIN, scale);

            // Свободная кисть проверяется на тех же правах, но только когда её ведёт поза:
            // в остальное время она принадлежит стойке, и её точка в позе ничего не значит.
            if (sample.UsesOffHand)
            {
                hand = math.max(
                    hand,
                    CharacterBodyVolume.Penetration(sample.OffHand, CharacterBodyVolume.HAND_MARGIN, scale));
            }

            if (withBlade == false)
                return hand;

            float blade = CharacterBodyVolume.SegmentPenetration(
                sample.Hand,
                TipOf(sample),
                CharacterBodyVolume.BLADE_MARGIN,
                scale,
                BLADE_STEPS);

            return math.max(hand, blade);
        }

        /// <summary>Поворот оружия в осях персонажа, отвечающий направлению клинка и крену.</summary>
        /// <remarks>
        /// Модель оружия смотрит вверх по своей оси Y, поэтому поворот строится от «вверх»
        /// к нужному направлению. Крен добавляется вокруг самого клинка — им лезвие
        /// поворачивается к цели, и без него катана резала бы плашмя.
        /// </remarks>
        public static quaternion WeaponRotation(in StrikeSample sample)
        {
            Quaternion aim = Quaternion.FromToRotation(Vector3.up, sample.BladeDirection);
            Quaternion roll = Quaternion.AngleAxis(sample.BladeRoll, sample.BladeDirection);

            return roll * aim;
        }

        /// <summary>Дуга из точки в точку со смещением контрольной точки от прямой.</summary>
        public static float3 Arc(float3 from, float3 to, float3 bow, float t)
        {
            // Квадратичная кривая Безье: середина отрезка, отодвинутая на заданное смещение.
            // Одной контрольной точки хватает — рез это дуга, а не змейка.
            float3 middle = (from + to) * 0.5f + bow;
            float inverse = 1f - t;

            return inverse * inverse * from + 2f * inverse * t * middle + t * t * to;
        }

        private static float Eased(float t, float ease)
        {
            return math.abs(ease - 1f) < 1e-3f ? t : math.pow(t, ease);
        }
    }
}

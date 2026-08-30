using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>
    /// Одна поза лука: где кисть с луком, куда смотрит его длинная ось и где кисть на тетиве.
    /// </summary>
    /// <remarks>
    /// Координаты — оси персонажа от ступней: X вправо, Y вверх, Z вперёд. Те же, в которых
    /// заданы позы ударов катаны и коробка тела.
    ///
    /// <b>Кистей здесь две, и это главное отличие от удара.</b> У катаны рисунок ведёт одна
    /// кисть, а вторая либо лежит на рукояти, либо стоит на месте покоя. У лука обе руки
    /// делают разное и обе видны: левая держит лук на вытянутой руке и почти не двигается,
    /// правая тянет тетиву назад и на выпуске уходит от неё.
    ///
    /// <b>Стрела остаётся на луке, а не в тянущей кисти.</b> У персонажа кисти — отдельные
    /// кубики без предплечий, а голова шириной 0.75 м: свести обе кисти на одну линию
    /// со стрелой и остаться в пределах длины руки нельзя. Поэтому стрела висит на луке
    /// и смотрит туда же, куда он, а тянущая кисть только читается как натяжение.
    /// </remarks>
    [Serializable]
    public sealed class BowPose
    {
        [SerializeField] private Vector3 _bowHand;
        [SerializeField] private Vector3 _bowUp = Vector3.up;
        [SerializeField, Range(-180f, 180f)] private float _bowRollDegrees;
        [SerializeField] private Vector3 _stringHand;
        [SerializeField, Range(-60f, 60f)] private float _leanDegrees;
        [SerializeField, Range(-90f, 90f)] private float _twistDegrees;
        [SerializeField, Range(-60f, 60f)] private float _headPitchDegrees;

        public BowPose()
        {
        }

        public BowPose(
            Vector3 bowHand,
            Vector3 stringHand,
            Vector3 bowUp,
            float bowRollDegrees = 0f,
            float leanDegrees = 0f,
            float twistDegrees = 0f,
            float headPitchDegrees = 0f)
        {
            _bowHand = bowHand;
            _stringHand = stringHand;
            _bowUp = bowUp;
            _bowRollDegrees = bowRollDegrees;
            _leanDegrees = leanDegrees;
            _twistDegrees = twistDegrees;
            _headPitchDegrees = headPitchDegrees;
        }

        /// <summary>Точка кисти, которая держит лук.</summary>
        public Vector3 BowHand => _bowHand;

        /// <summary>Точка кисти на тетиве.</summary>
        public Vector3 StringHand => _stringHand;

        /// <summary>Длинная ось лука. Нормализуется при чтении: в инспекторе удобнее «на глаз».</summary>
        public Vector3 BowUp => _bowUp.sqrMagnitude < 1e-6f ? Vector3.up : _bowUp.normalized;

        /// <summary>Наклон лука вокруг собственной оси. Им плоскость лука разворачивается к цели.</summary>
        public float BowRollDegrees => _bowRollDegrees;

        /// <summary>Наклон корпуса вперёд.</summary>
        public float LeanDegrees => _leanDegrees;

        /// <summary>Скрутка корпуса вправо.</summary>
        public float TwistDegrees => _twistDegrees;

        /// <summary>Встречный наклон головы.</summary>
        public float HeadPitchDegrees => _headPitchDegrees;
    }

    /// <summary>Одна фаза натяжения: откуда, куда, по какой дуге и с каким разгоном.</summary>
    /// <remarks>
    /// Дуги здесь нужны не ради рисунка, а ради тела: прямая от точки у лука до точки
    /// у плеча проходит сквозь грудь. Кисть обязана обойти корпус снаружи, и смещение
    /// контрольной точки — самый короткий способ это сказать.
    /// </remarks>
    [Serializable]
    public sealed class BowPhaseMotion
    {
        [SerializeField] private BowPose _from = new BowPose();
        [SerializeField] private BowPose _to = new BowPose();
        [SerializeField] private Vector3 _bowHandArc;
        [SerializeField] private Vector3 _stringHandArc;

        /// <remarks>
        /// Больше единицы — движение копится к концу фазы, меньше — выстреливает в начале.
        /// У натяжения это нарастающее усилие, у выпуска — мгновенный сброс.
        /// </remarks>
        [SerializeField, Range(0.25f, 4f)] private float _ease = 1f;

        public BowPhaseMotion()
        {
        }

        public BowPhaseMotion(BowPose from, BowPose to, float ease = 1f)
            : this(from, to, Vector3.zero, Vector3.zero, ease)
        {
        }

        public BowPhaseMotion(BowPose from, BowPose to, Vector3 bowHandArc, Vector3 stringHandArc, float ease = 1f)
        {
            _from = from;
            _to = to;
            _bowHandArc = bowHandArc;
            _stringHandArc = stringHandArc;
            _ease = ease;
        }

        public BowPose From => _from;
        public BowPose To => _to;

        /// <summary>Смещение контрольной точки дуги кисти с луком.</summary>
        public Vector3 BowHandArc => _bowHandArc;

        /// <summary>Смещение контрольной точки дуги тянущей кисти. Ею она обходит корпус.</summary>
        public Vector3 StringHandArc => _stringHandArc;

        public float Ease => _ease < 0.25f ? 1f : _ease;
    }

    /// <summary>Весь выстрел: натяжение, удержание, выпуск и отход.</summary>
    /// <remarks>
    /// Фазы те же, что у симуляции (<c>Draw</c>, <c>Hold</c>, <c>Release</c>,
    /// <c>Recovery</c>), и длительности берутся из боевого каталога — здесь только рисунок.
    /// Удержание при этом длится столько, сколько игрок держит кнопку, поэтому его фаза
    /// задаёт не путь из точки в точку, а лёгкое дыхание вокруг полного натяга.
    /// </remarks>
    [Serializable]
    public sealed class BowMotionData
    {
        [SerializeField] private BowPhaseMotion _draw = new BowPhaseMotion();
        [SerializeField] private BowPhaseMotion _hold = new BowPhaseMotion();
        [SerializeField] private BowPhaseMotion _release = new BowPhaseMotion();
        [SerializeField] private BowPhaseMotion _recovery = new BowPhaseMotion();

        public BowMotionData()
        {
        }

        public BowMotionData(
            BowPhaseMotion draw,
            BowPhaseMotion hold,
            BowPhaseMotion release,
            BowPhaseMotion recovery)
        {
            _draw = draw;
            _hold = hold;
            _release = release;
            _recovery = recovery;
        }

        public BowPhaseMotion Draw => _draw;
        public BowPhaseMotion Hold => _hold;
        public BowPhaseMotion Release => _release;
        public BowPhaseMotion Recovery => _recovery;

        /// <summary>Есть ли у лука заданное движение. Пустой блок означает «рисунка нет».</summary>
        public bool IsFilled =>
            _draw != null && _hold != null && _release != null && _recovery != null
            && _draw.To.BowHand != Vector3.zero;
    }
}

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
    /// <b>Точка тянущей кисти — это настоящий нок стрелы.</b> От неё каждый кадр строятся
    /// обе половины тетивы и туда же ставится хвост стрелы. Кисть, тетива и стрела поэтому
    /// не могут разъехаться при смене позы или наклоне взгляда.
    /// </remarks>
    [Serializable]
    public sealed class BowPose
    {
        [Tooltip("Where the hand holding the bow is, relative to the feet of the character, in meters.")]
        [SerializeField] private Vector3 _bowHand;

        [Tooltip("Which way the upper limb of the bow points. Length is ignored, only the direction matters.")]
        [SerializeField] private Vector3 _bowUp = Vector3.up;

        [Tooltip("Roll of the bow around its own length, in degrees.")]
        [SerializeField, Range(-180f, 180f)] private float _bowRollDegrees;

        [Tooltip("Where the hand pulling the string is, in meters. It sets how far and to which side the string is drawn; the actual nock is computed from the shot line.")]
        [SerializeField] private Vector3 _stringHand;

        [Tooltip("Forward lean of the body, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _leanDegrees;

        [Tooltip("Twist of the spine and chest around the body, in degrees.")]
        [SerializeField, Range(-90f, 90f)] private float _twistDegrees;

        [Tooltip("Head tilt up or down, in degrees.")]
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
        [Tooltip("Pose the phase starts from.")]
        [SerializeField] private BowPose _from = new BowPose();

        [Tooltip("Pose the phase ends at.")]
        [SerializeField] private BowPose _to = new BowPose();

        [Tooltip("How far the bow hand bows away from the straight line between the two poses, in meters.")]
        [SerializeField] private Vector3 _bowHandArc;

        [Tooltip("How far the string hand bows away from its straight line, in meters.")]
        [SerializeField] private Vector3 _stringHandArc;

        /// <remarks>
        /// Больше единицы — движение копится к концу фазы, меньше — выстреливает в начале.
        /// У натяжения это нарастающее усилие, у выпуска — мгновенный сброс.
        /// </remarks>
        [Tooltip("Shape of the movement in time. One is even; below one starts fast and brakes; above one starts slow and accelerates.")]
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
        [Tooltip("Draw: the string is pulled back.")]
        [SerializeField] private BowPhaseMotion _draw = new BowPhaseMotion();

        [Tooltip("Hold: the string stays drawn while the player aims.")]
        [SerializeField] private BowPhaseMotion _hold = new BowPhaseMotion();

        [Tooltip("Release: the string is let go and the arrow leaves.")]
        [SerializeField] private BowPhaseMotion _release = new BowPhaseMotion();

        [Tooltip("Recovery: the arms come back to the guard.")]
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

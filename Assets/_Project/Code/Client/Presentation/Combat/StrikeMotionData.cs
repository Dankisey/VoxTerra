using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Какая нога ведётся позой действия. Обычному удару нога не нужна вовсе.</summary>
    /// <remarks>
    /// Сторона принадлежит всему движению, а не отдельной фазе: нога, сменившаяся посреди
    /// пинка, — это уже не пинок, а ошибка авторинга, и запретить её проще всего одним полем.
    ///
    /// Пока сторона <see cref="None"/>, стопы целиком принадлежат процедурному шагателю, как
    /// и раньше. Способности, которые бьют ногой, забирают одну стопу на время действия
    /// и возвращают её тем же спадом веса, каким возвращается кисть.
    /// </remarks>
    public enum StrikeFootSide : byte
    {
        None,
        Left,
        Right
    }

    /// <summary>
    /// Одна поза удара: где кисть, куда смотрит клинок и что делает корпус.
    /// </summary>
    /// <remarks>
    /// Координаты — оси персонажа от его ступней: X вправо, Y вверх, Z вперёд. Это те же
    /// оси, в которых задаются места кусков оружия, и те же, в которых считается коробка
    /// тела, — одна система на весь слой отображения.
    /// </remarks>
    [Serializable]
    public sealed class StrikePose
    {
        [Tooltip("Where the weapon hand is, relative to the feet of the character, in meters.")]
        [SerializeField] private Vector3 _hand;

        [Tooltip("Which way the blade points from the hand. Length is ignored, only the direction matters.")]
        [SerializeField] private Vector3 _bladeDirection = Vector3.up;

        [Tooltip("Roll of the blade around its own length, in degrees. This is which way the edge faces.")]
        [SerializeField, Range(-180f, 180f)] private float _bladeRollDegrees;

        [Tooltip("Forward lean of the body, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _leanDegrees;

        [Tooltip("Twist of the spine and chest around the body, in degrees.")]
        [SerializeField, Range(-90f, 90f)] private float _twistDegrees;

        [Tooltip("Head tilt up or down, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _headPitchDegrees;

        [Tooltip("Where the free hand is, in the same axes. Only read when the motion says it drives the off hand.")]
        [SerializeField] private Vector3 _offHand;

        public StrikePose()
        {
        }

        public StrikePose(
            Vector3 hand,
            Vector3 bladeDirection,
            float bladeRollDegrees = 0f,
            float leanDegrees = 0f,
            float twistDegrees = 0f,
            float headPitchDegrees = 0f,
            Vector3 offHand = default(Vector3))
        {
            _hand = hand;
            _bladeDirection = bladeDirection;
            _bladeRollDegrees = bladeRollDegrees;
            _leanDegrees = leanDegrees;
            _twistDegrees = twistDegrees;
            _headPitchDegrees = headPitchDegrees;
            _offHand = offHand;
        }

        /// <summary>Точка хвата правой руки в осях персонажа от ступней.</summary>
        public Vector3 Hand => _hand;

        /// <summary>Куда смотрит клинок. Нормализуется при чтении: в инспекторе удобнее «на глаз».</summary>
        public Vector3 BladeDirection =>
            _bladeDirection.sqrMagnitude < 1e-6f ? Vector3.up : _bladeDirection.normalized;

        /// <summary>Крен клинка вокруг собственной оси. Им поворачивается лезвие к цели.</summary>
        public float BladeRollDegrees => _bladeRollDegrees;

        /// <summary>Наклон корпуса вперёд.</summary>
        public float LeanDegrees => _leanDegrees;

        /// <summary>Скрутка корпуса вправо.</summary>
        public float TwistDegrees => _twistDegrees;

        /// <summary>Встречный наклон головы. Держит её горизонтально, когда корпус складывается.</summary>
        public float HeadPitchDegrees => _headPitchDegrees;

        /// <summary>Точка свободной кисти. Значима только у движения, которое её ведёт.</summary>
        public Vector3 OffHand => _offHand;
    }

    /// <summary>
    /// Одна фаза удара: откуда, куда и по какой дуге.
    /// </summary>
    /// <remarks>
    /// Дуга задаётся смещением средней точки, а не третьей позой: так проще держать в голове
    /// «клинок идёт не по прямой, а вот настолько в сторону». Прямая между началом и концом
    /// как раз и давала «джеб» вместо реза.
    ///
    /// <b>Кисть и кончик ведутся отдельно.</b> Кончик — это не следствие поворота кисти,
    /// а собственная дуга: в клипах именно это и не удавалось задать, потому что там
    /// интерполируются углы суставов, а не траектория клинка.
    /// </remarks>
    [Serializable]
    public sealed class StrikePhaseMotion
    {
        [Tooltip("Pose the phase starts from.")]
        [SerializeField] private StrikePose _from = new StrikePose();

        [Tooltip("Pose the phase ends at.")]
        [SerializeField] private StrikePose _to = new StrikePose();

        [Tooltip("How far the hand bows away from the straight line between the two poses, in meters. This is what makes a cut an arc rather than a slide.")]
        [SerializeField] private Vector3 _handArc;

        [Tooltip("How far the blade tip bows away from its straight line, in meters.")]
        [SerializeField] private Vector3 _tipArc;

        [Tooltip("Where the driven foot starts, relative to the feet of the character. Only read when the motion names a side.")]
        [SerializeField] private Vector3 _footFrom;

        [Tooltip("Where the driven foot ends.")]
        [SerializeField] private Vector3 _footTo;

        [Tooltip("How far the foot bows away from the straight line between the two points, in meters.")]
        [SerializeField] private Vector3 _footArc;

        [Tooltip("How far the free hand bows away from its straight line, in meters. Only read when the motion drives the off hand.")]
        [SerializeField] private Vector3 _offHandArc;

        [Tooltip("Tilt of the driven foot at the start of the phase, in degrees. Plus points the toes down, minus pulls them up towards the shin.")]
        [SerializeField, Range(-60f, 60f)] private float _footPitchFromDegrees;

        [Tooltip("Tilt of the driven foot at the end of the phase, in degrees.")]
        [SerializeField, Range(-60f, 60f)] private float _footPitchToDegrees;

        /// <remarks>
        /// Больше единицы — движение копится к концу фазы, меньше — выстреливает в начале.
        /// У замаха это разгон, у отхода — торможение.
        /// </remarks>
        [Tooltip("Shape of the movement in time. One is even; below one starts fast and brakes; above one starts slow and accelerates.")]
        [SerializeField, Range(0.25f, 4f)] private float _ease = 1f;

        /// <remarks>
        /// Сколько фазы поза стоит <b>до</b> начала движения. Нужно там, где одна фаза
        /// обязана сначала дать позе постоять, а потом уехать: у последнего удара связки
        /// фиксация сперва держит финальную позу и только потом уводит клинок в ножны.
        /// Гасить импакт сразу же нельзя — он не успевает возникнуть.
        /// </remarks>
        [Tooltip("Share of the phase the pose simply stands still before the movement starts. Used by the finish of the last strike: the pose holds, and only then the blade goes back into its sheath.")]
        [SerializeField, Range(0f, 0.9f)] private float _holdShare;

        public StrikePhaseMotion()
        {
        }

        public StrikePhaseMotion(
            StrikePose from,
            StrikePose to,
            Vector3 handArc,
            Vector3 tipArc,
            float ease = 1f,
            float holdShare = 0f)
            : this(from, to, handArc, tipArc, Vector3.zero, Vector3.zero, Vector3.zero, ease, holdShare)
        {
        }

        public StrikePhaseMotion(
            StrikePose from,
            StrikePose to,
            Vector3 handArc,
            Vector3 tipArc,
            Vector3 footFrom,
            Vector3 footTo,
            Vector3 footArc,
            float ease = 1f,
            float holdShare = 0f,
            float footPitchFromDegrees = 0f,
            float footPitchToDegrees = 0f,
            Vector3 offHandArc = default(Vector3))
        {
            _from = from;
            _to = to;
            _handArc = handArc;
            _tipArc = tipArc;
            _footFrom = footFrom;
            _footTo = footTo;
            _footArc = footArc;
            _ease = ease;
            _holdShare = holdShare;
            _footPitchFromDegrees = footPitchFromDegrees;
            _footPitchToDegrees = footPitchToDegrees;
            _offHandArc = offHandArc;
        }

        public StrikePose From => _from;
        public StrikePose To => _to;

        /// <summary>
        /// Смещение контрольной точки дуги кисти от прямой между началом и концом.
        /// </summary>
        /// <remarks>
        /// Это смещение <b>контрольной</b> точки: сама середина кривой отходит от прямой
        /// на половину от него. Кривая квадратичная, и её середина — это P0/4 + P1/2 + P2/4.
        /// </remarks>
        public Vector3 HandArc => _handArc;

        /// <summary>Смещение средней точки дуги кончика клинка.</summary>
        public Vector3 TipArc => _tipArc;

        /// <summary>Откуда идёт ведомая стопа.</summary>
        public Vector3 FootFrom => _footFrom;

        /// <summary>Куда приходит ведомая стопа.</summary>
        public Vector3 FootTo => _footTo;

        /// <summary>Смещение контрольной точки дуги стопы: пинок идёт по дуге, а не по прямой.</summary>
        public Vector3 FootArc => _footArc;

        /// <summary>Смещение контрольной точки дуги свободной кисти.</summary>
        /// <remarks>
        /// Своя дуга, а не общая с ведущей кистью: руки в жесте расходятся, и общая дуга
        /// увела бы их в одну сторону. Прямая между двумя точками при этом обычно проходит
        /// сквозь голову — ровно за этим дуга и нужна.
        /// </remarks>
        public Vector3 OffHandArc => _offHandArc;

        /// <summary>Наклон ведомой стопы в начале фазы. Минус — носок на себя.</summary>
        public float FootPitchFromDegrees => _footPitchFromDegrees;

        /// <summary>Наклон ведомой стопы в конце фазы.</summary>
        public float FootPitchToDegrees => _footPitchToDegrees;

        public float Ease => _ease < 0.25f ? 1f : _ease;

        /// <summary>Доля фазы, которую поза стоит до начала движения.</summary>
        public float HoldShare => _holdShare <= 0f ? 0f : Mathf.Min(_holdShare, 0.9f);
    }

    /// <summary>Весь удар: четыре фазы, каждая своими числами.</summary>
    /// <remarks>
    /// Фазы те же, что у симуляции, и длительности берутся оттуда же — из боевого каталога.
    /// Здесь только рисунок; ни одно число отсюда не может изменить, когда открывается окно
    /// попадания.
    ///
    /// <b>Фиксация — такая же фаза, как остальные, просто почти без движения.</b> В ней
    /// персонаж держит финальную позу удара, и её длительность задаёт боевой каталог.
    /// Мёртвой она не сделана нарочно: пара сантиметров осадки за первые тики читаются
    /// как вес клинка, а замерший намертво кадр — как зависшая игра.
    /// </remarks>
    [Serializable]
    public sealed class StrikeMotionData
    {
        [Tooltip("Wind up: the blade is carried back and the attack is announced.")]
        [SerializeField] private StrikePhaseMotion _windup = new StrikePhaseMotion();

        [Tooltip("Active phase: the cut itself, the only part that can hit.")]
        [SerializeField] private StrikePhaseMotion _active = new StrikePhaseMotion();

        [Tooltip("Recovery: the blade is braked after the cut.")]
        [SerializeField] private StrikePhaseMotion _recovery = new StrikePhaseMotion();

        [Tooltip("Finish: the final pose is held, and this is what sells the weight of the strike.")]
        [SerializeField] private StrikePhaseMotion _finish = new StrikePhaseMotion();

        [Tooltip("Which foot the motion drives, if any. Leave at None for anything that hits with the weapon: the walker keeps both feet.")]
        [SerializeField] private StrikeFootSide _footSide;

        [Tooltip("Drive the free hand too, from the off hand point of each pose. Needed by gestures made with both hands, like a war cry.")]
        [SerializeField] private bool _usesOffHand;

        public StrikeMotionData()
        {
        }

        public StrikeMotionData(
            StrikePhaseMotion windup,
            StrikePhaseMotion active,
            StrikePhaseMotion recovery,
            StrikePhaseMotion finish = null)
        {
            _windup = windup;
            _active = active;
            _recovery = recovery;
            _finish = finish ?? new StrikePhaseMotion(recovery.To, recovery.To, Vector3.zero, Vector3.zero);
        }

        public StrikeMotionData(
            StrikePhaseMotion windup,
            StrikePhaseMotion active,
            StrikePhaseMotion recovery,
            StrikePhaseMotion finish,
            StrikeFootSide footSide,
            bool usesOffHand = false)
            : this(windup, active, recovery, finish)
        {
            _footSide = footSide;
            _usesOffHand = usesOffHand;
        }

        public StrikePhaseMotion Windup => _windup;
        public StrikePhaseMotion Active => _active;
        public StrikePhaseMotion Recovery => _recovery;

        /// <summary>Фиксация: финальная поза удара, которую персонаж держит после отхода.</summary>
        public StrikePhaseMotion Finish => _finish;

        /// <summary>Нога, которую ведёт это движение. <see cref="StrikeFootSide.None"/> — никакая.</summary>
        public StrikeFootSide FootSide => _footSide;

        /// <summary>Ведёт ли движение вторую кисть. Нужно жестам, которые делают обеими руками.</summary>
        /// <remarks>
        /// По умолчанию вторая кисть принадлежит процедурной стойке или лежит на рукояти,
        /// и это верно для всех ударов оружия. Клич — первый случай, где поза обязана вести
        /// обе руки: жест силы одной рукой не читается.
        /// </remarks>
        public bool UsesOffHand => _usesOffHand;

        /// <summary>Есть ли у удара заданное движение. Пустой блок означает «рисунка нет».</summary>
        public bool IsFilled =>
            _windup != null && _active != null && _recovery != null && _finish != null
            && (_windup.To.Hand != Vector3.zero || _active.To.Hand != Vector3.zero);
    }
}

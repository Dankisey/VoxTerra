using System;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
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

        public StrikePose()
        {
        }

        public StrikePose(
            Vector3 hand,
            Vector3 bladeDirection,
            float bladeRollDegrees = 0f,
            float leanDegrees = 0f,
            float twistDegrees = 0f,
            float headPitchDegrees = 0f)
        {
            _hand = hand;
            _bladeDirection = bladeDirection;
            _bladeRollDegrees = bladeRollDegrees;
            _leanDegrees = leanDegrees;
            _twistDegrees = twistDegrees;
            _headPitchDegrees = headPitchDegrees;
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
        {
            _from = from;
            _to = to;
            _handArc = handArc;
            _tipArc = tipArc;
            _ease = ease;
            _holdShare = holdShare;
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

        public StrikePhaseMotion Windup => _windup;
        public StrikePhaseMotion Active => _active;
        public StrikePhaseMotion Recovery => _recovery;

        /// <summary>Фиксация: финальная поза удара, которую персонаж держит после отхода.</summary>
        public StrikePhaseMotion Finish => _finish;

        /// <summary>Есть ли у удара заданное движение. Пустой блок означает «рисунка нет».</summary>
        public bool IsFilled =>
            _windup != null && _active != null && _recovery != null && _finish != null
            && (_windup.To.Hand != Vector3.zero || _active.To.Hand != Vector3.zero);
    }
}

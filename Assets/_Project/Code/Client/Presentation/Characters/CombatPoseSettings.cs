using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Боевые позы и клипы: рывок, возврат после удара, стойка лучника, отладочный клип.</summary>
    /// <remarks>
    /// <b>Аниматор здесь сэмплер, а не хозяин времени.</b> Позицию внутри клипа задаём мы
    /// из номера тика, а скорость аниматора — ноль. Клип не гаснет на последнем кадре:
    /// он держит последнюю позу ещё несколько тиков с падающим весом, и за это время
    /// процедурный слой забирает кости обратно.
    /// </remarks>
    [CreateAssetMenu(fileName = "CombatPoseSettings", menuName = "CubePG/Characters/Animation/CombatPose")]
    public sealed class CombatPoseSettings : ScriptableObject
    {
        [Tooltip("How far the body leans into a dodge, in degrees.")]
        [SerializeField, Range(0f, 45f)] private float _dodgeLeanDegrees = 18f;

        [Tooltip("How far the hands trail behind the dodge direction, in meters.")]
        [SerializeField, Min(0f)] private float _dodgeHandTrail = 0.1896f;

        [Tooltip("How far the feet trail behind the dodge direction, in meters.")]
        [SerializeField, Min(0f)] private float _dodgeFootTrail = 0.237f;

        [Tooltip("How quickly the dodge pose blends in and out, in seconds.")]
        [SerializeField, Min(0.01f)] private float _dodgePoseTimeConstant = 0.04f;

        [Tooltip("Animator state the debug clip key plays. Combat actions pick their own state from the animation catalog.")]
        [SerializeField] private string _clipStateName = "Capoeira";

        [Tooltip("How long the debug clip runs, in ticks.")]
        [SerializeField, Min(1)] private int _clipTicks = 103;

        [Tooltip("Ticks a clip takes to take the bones over from the procedural pose.")]
        [SerializeField, Min(0)] private int _clipBlendInTicks = 2;

        [Tooltip("Ticks a clip holds its last pose while the procedural layer takes the bones back. Without it the hands jump home in a single frame.")]
        [SerializeField, Min(0)] private int _clipBlendOutTicks = 3;

        [Tooltip("Ticks the strike pose takes to hand the hand and body back to the standing pose after the action ends.")]
        [SerializeField, Min(1)] private int _strikeReleaseTicks = 1;

        [Tooltip("Ticks an interrupted strike keeps moving while it fades out. A parried swing is cut at the start of its active phase and would vanish in one frame without this.")]
        [SerializeField, Min(1)] private int _strikeInterruptTicks = 4;

        [Tooltip("How far the hips, torso and feet turn sideways while the bow is drawn, in degrees. An archer stands in profile.")]
        [SerializeField, Range(0f, 90f)] private float _aimStanceDegrees = 90f;

        [Tooltip("How quickly the sideways archer stance blends in and out, in seconds. On a single frame it reads as a jerk of the whole body.")]
        [SerializeField, Min(0.01f)] private float _aimStanceTimeConstant = 0.12f;

        /// <summary>Наклон корпуса к направлению скользящего рывка.</summary>
        public float DodgeLeanDegrees => _dodgeLeanDegrees;

        /// <summary>Насколько кисти отлетают назад от направления рывка.</summary>
        public float DodgeHandTrail => _dodgeHandTrail;

        /// <summary>Насколько визуальные стопы отлетают назад от направления рывка.</summary>
        public float DodgeFootTrail => _dodgeFootTrail;

        /// <summary>Время входа в позу рывка и выхода из неё.</summary>
        public float DodgePoseTimeConstant => _dodgePoseTimeConstant;

        /// <summary>Имя состояния в контроллере аниматора, которое сэмплирует шагатель.</summary>
        public string ClipStateName => _clipStateName;

        /// <summary>Длительность клипа в тиках. По ней считается позиция внутри него.</summary>
        public int ClipTicks => _clipTicks;

        /// <summary>За сколько тиков клип забирает верх тела у процедурного слоя.</summary>
        public int ClipBlendInTicks => _clipBlendInTicks;

        /// <summary>Сколько тиков после последнего кадра клип отдаёт верх тела обратно.</summary>
        public int ClipBlendOutTicks => _clipBlendOutTicks;

        /// <summary>
        /// За сколько тиков поза удара отдаёт кости процедурной стойке, когда действие кончилось.
        /// </summary>
        /// <remarks>
        /// Число ощущений, а не правило боя: симуляция к этому моменту уже вышла из действия,
        /// и следующий удар может начаться прямо посреди возврата — он просто перебьёт его
        /// своим замахом.
        /// </remarks>
        public int StrikeReleaseTicks => _strikeReleaseTicks;

        /// <summary>Сколько тиков прерванный удар продолжает движение, гасясь.</summary>
        /// <remarks>
        /// Больше обычного возврата, и намеренно: обычный отдаёт кости после <b>доигранного</b>
        /// удара, которому двигаться уже некуда, а прерванный гасят в начале активной фазы —
        /// то есть ровно там, где начинается видимый рез.
        /// </remarks>
        public int StrikeInterruptTicks => _strikeInterruptTicks;

        /// <summary>
        /// На сколько градусов корпус и ноги разворачиваются от курса взгляда, пока игрок целится.
        /// </summary>
        /// <remarks>
        /// Так стоит настоящий лучник: корпус боком к цели, руки на линии выстрела, голова
        /// повёрнута обратно. Нам это нужно ради читаемости — со стороны камеры натяжение
        /// видно в профиль, а не в спину.
        ///
        /// Разворачиваются только таз, корпус и стопы. Кисти остаются там, куда их поставила
        /// поза, то есть на линии выстрела, а голова — на курсе взгляда: она и даёт тот самый
        /// встречный поворот.
        /// </remarks>
        public float AimStanceDegrees => _aimStanceDegrees;

        /// <summary>За сколько секунд стойка приходит в разворот и обратно.</summary>
        public float AimStanceTimeConstant => _aimStanceTimeConstant;
    }
}

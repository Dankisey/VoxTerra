using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Боевые позы: рывок, возврат после удара и стойка лучника.</summary>
    /// <remarks>
    /// Клипов среди этих чисел нет и быть не может: боевые действия рисуются кодом по номеру
    /// тика, а аниматор из проекта убран вместе с гуманоидным аватаром.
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

using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Боевые позы: рывок, возврат после удара и стойка лучника. Клипов среди них нет.</summary>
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

        [Tooltip("How quickly the drawn bow follows the pitch the arrow will fly at, in seconds. Hides the jump when a short draw is released.")]
        [SerializeField, Min(0.01f)] private float _bowPitchTimeConstant = 0.06f;

        public float DodgeLeanDegrees => _dodgeLeanDegrees;
        public float DodgeHandTrail => _dodgeHandTrail;
        public float DodgeFootTrail => _dodgeFootTrail;
        public float DodgePoseTimeConstant => _dodgePoseTimeConstant;

        /// <summary>За сколько тиков поза удара отдаёт кости стойке, когда действие кончилось.</summary>
        /// <remarks>Число ощущений, а не правило боя: следующий удар может начаться посреди возврата и перебить его.</remarks>
        public int StrikeReleaseTicks => _strikeReleaseTicks;

        /// <summary>Сколько тиков прерванный удар продолжает движение, гасясь.</summary>
        /// <remarks>Дольше обычного возврата: прерванный гасят в начале активной фазы, там, где рез только начинается.</remarks>
        public int StrikeInterruptTicks => _strikeInterruptTicks;

        /// <summary>На сколько градусов таз, корпус и стопы разворачиваются от взгляда, пока игрок целится.</summary>
        /// <remarks>
        /// Лучник стоит боком — со стороны камеры натяжение видно в профиль. Кисти остаются на линии
        /// выстрела, голова на курсе взгляда: встречный поворот получается сам.
        /// </remarks>
        public float AimStanceDegrees => _aimStanceDegrees;

        public float AimStanceTimeConstant => _aimStanceTimeConstant;
        public float BowPitchTimeConstant => _bowPitchTimeConstant;
    }
}

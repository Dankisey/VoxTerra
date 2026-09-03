using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Корпус, голова, дыхание и присед.</summary>
    /// <remarks>
    /// Качание корпуса от фазы походки и крен прыжка складывать нельзя: качание в воздухе
    /// продолжает колебаться и весь полёт тянет тело обратно. Пока идёт крен прыжка,
    /// качание гасится.
    /// </remarks>
    [CreateAssetMenu(fileName = "BodyAnimationSettings", menuName = "CubePG/Characters/Animation/Body Animation")]
    public sealed class BodyAnimationSettings : ScriptableObject
    {
        [Tooltip("Length of one full breath cycle while standing still, in seconds.")]
        [SerializeField, Min(0.5f)] private float _breathSeconds = 4f;

        [Tooltip("How far the body rises and falls with the breath, in meters.")]
        [SerializeField, Min(0f)] private float _breathHeight = 0.014f;

        [Tooltip("How much the hands follow the breath, as a share of the body movement.")]
        [SerializeField, Range(0f, 0.3f)] private float _breathHandLiftShare = 0.05f;

        [Tooltip("How far the body banks sideways on a running jump, in degrees. A jump from standing does not bank at all.")]
        [SerializeField, Range(0f, 30f)] private float _jumpRollDegrees = 4f;

        [Tooltip("How quickly the jump bank blends in and out, in seconds.")]
        [SerializeField, Min(0.01f)] private float _jumpRollTimeConstant = 0.22f;

        [Tooltip("How far the body bobs up and down over a step cycle, in meters.")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.0593f;

        [Tooltip("How far the body rocks side to side over a step cycle, in degrees.")]
        [SerializeField, Range(0f, 20f)] private float _rollDegrees = 5f;

        [Tooltip("How quickly the body sway follows the gait phase, in seconds.")]
        [SerializeField, Min(0.01f)] private float _swayTimeConstant = 0.09f;

        [Tooltip("How far the body leans forward at full running speed, in degrees.")]
        [SerializeField, Range(0f, 30f)] private float _runLeanDegrees = 6f;

        [Tooltip("Extra lean per unit of acceleration, in degrees. Leans into a start and away from a stop.")]
        [SerializeField, Min(0f)] private float _leanDegreesPerAcceleration = 0.5f;

        [Tooltip("Total lean the body may reach, in degrees, however it was accumulated.")]
        [SerializeField, Range(0f, 40f)] private float _maxLeanDegrees = 22f;

        [Tooltip("How quickly the lean follows its target, in seconds.")]
        [SerializeField, Min(0.01f)] private float _leanTimeConstant = 0.1f;

        [Tooltip("How far the head may turn away from the body, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _maxHeadYawDegrees = 70f;

        [Tooltip("How far the head may tilt up or down, in degrees.")]
        [SerializeField, Range(0f, 80f)] private float _maxHeadPitchDegrees = 45f;

        [Tooltip("How quickly the head follows the look direction, in seconds.")]
        [SerializeField, Min(0.01f)] private float _headTimeConstant = 0.12f;

        [Tooltip("How far the hips may drop below the rest pose, in meters. Also caps what an animation clip may fold the character into.")]
        [SerializeField, Min(0f)] private float _maxCrouch = 0.1422f;

        [Tooltip("Crouch depth gained per unit of landing speed, in meters.")]
        [SerializeField, Min(0f)] private float _landingCrouchPerFallSpeed = 0.0166f;

        [Tooltip("How long the character takes to stand back up after a landing crouch, in seconds.")]
        [SerializeField, Min(0.01f)] private float _crouchRecoverySeconds = 0.28f;

        /// <summary>Период дыхания в покое, в секундах.</summary>
        /// <remarks>
        /// Дыхание видно только когда персонаж стоит на земле и не движется: в движении его
        /// перекрывает качание от походки, а в воздухе оно неуместно. Скорость в игре одна,
        /// поэтому переход между «стоит» и «движется» и так мгновенный — плавность тут
        /// не нужна, нужна только чистая отработка покоя.
        /// </remarks>
        public float BreathSeconds => _breathSeconds;

        /// <summary>Половина хода таза на вдохе, в метрах при единичном масштабе.</summary>
        public float BreathHeight => _breathHeight;

        /// <summary>Половина хода кистей на вдохе, долей длины руки.</summary>
        public float BreathHandLiftShare => _breathHandLiftShare;

        /// <summary>
        /// Крен корпуса в момент отрыва от земли.
        /// </summary>
        /// <remarks>
        /// Знак чередуется от прыжка к прыжку. Без этого серия прыжков с зажатой клавишей
        /// выглядит одинаковыми копиями одного кадра: тело каждый раз уходит в ту же сторону,
        /// и повтор виден сразу. Живой человек отталкивается то одной ногой, то другой.
        /// </remarks>
        public float JumpRollDegrees => _jumpRollDegrees;

        /// <summary>За сколько крен отрыва рассасывается.</summary>
        public float JumpRollTimeConstant => _jumpRollTimeConstant;

        /// <summary>Размах покачивания корпуса по вертикали за шаг.</summary>
        public float BobHeight => _bobHeight;

        /// <summary>Крен корпуса от фазы шага.</summary>
        public float RollDegrees => _rollDegrees;

        /// <summary>
        /// Время сглаживания качания и крена корпуса.
        /// </summary>
        /// <remarks>
        /// Не украшение. Оба идут от фазы походки, а частота шагов выводится из скорости:
        /// у персонажа с короткими ногами на бегу выходит до дюжины шагов в секунду, то есть
        /// крен до шести герц, а подъём-опускание таза до двенадцати. Несглаженные, они
        /// читаются не как походка, а как дребезг тела и головы из стороны в сторону —
        /// ровно эта жалоба и пришла с приёмки. Фильтр сам пропускает медленную походку
        /// и давит быструю, и подбирать его под каждую скорость не надо.
        /// </remarks>
        public float SwayTimeConstant => _swayTimeConstant;

        /// <summary>
        /// Постоянный наклон корпуса вперёд на полной скорости.
        /// </summary>
        /// <remarks>
        /// Отдельно от наклона по ускорению, и это главное изменение в ощущении бега.
        /// Раньше наклон шёл только от ускорения — а ускорение в этой игре мгновенное:
        /// скорость выставляется за один тик, всплеск живёт один кадр, сглаживание съедает
        /// его почти целиком. На ровном бегу тело поэтому стояло прямо и выглядело
        /// скользящим.
        /// </remarks>
        public float RunLeanDegrees => _runLeanDegrees;

        /// <summary>Наклон корпуса на каждую единицу ускорения.</summary>
        public float LeanDegreesPerAcceleration => _leanDegreesPerAcceleration;

        /// <summary>Предел наклона корпуса.</summary>
        public float MaxLeanDegrees => _maxLeanDegrees;

        /// <summary>Время сглаживания наклона.</summary>
        public float LeanTimeConstant => _leanTimeConstant;

        /// <summary>Предельный доворот головы относительно курса корпуса.</summary>
        public float MaxHeadYawDegrees => _maxHeadYawDegrees;

        /// <summary>Предельный наклон головы вверх и вниз.</summary>
        public float MaxHeadPitchDegrees => _maxHeadPitchDegrees;

        /// <summary>Время, за которое голова доворачивается к взгляду.</summary>
        public float HeadTimeConstant => _headTimeConstant;

        /// <summary>
        /// Предельная глубина любого приседа относительно позы покоя: и процедурного,
        /// и записанного в клипе.
        /// </summary>
        public float MaxCrouch => _maxCrouch;

        /// <summary>Насколько глубоко таз приседает на каждую единицу скорости падения.</summary>
        public float LandingCrouchPerFallSpeed => _landingCrouchPerFallSpeed;

        /// <summary>За сколько секунд присед распрямляется.</summary>
        public float CrouchRecoverySeconds => _crouchRecoverySeconds;
    }
}

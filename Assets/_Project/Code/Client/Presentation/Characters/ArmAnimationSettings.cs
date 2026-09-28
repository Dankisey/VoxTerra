using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Руки и кисти: поза стоя, поза в движении и разведение в воздухе.</summary>
    /// <remarks>
    /// Стоя кисть висит маятником на плече, в движении несётся выше и впереди плеча со смещениями
    /// в метрах; между позами — смесь по скорости. У маятника продольный ход тянет вертикальный,
    /// и без второй позы движение читалось ходьбой с прямыми руками.
    /// </remarks>
    [CreateAssetMenu(fileName = "ArmAnimationSettings", menuName = "CubePG/Characters/Animation/Arm Animation")]
    public sealed class ArmAnimationSettings : ScriptableObject
    {
        [Tooltip("How far a hand may leave its shoulder, as a share of arm length. Above that only the excess is trimmed.")]
        [SerializeField, Range(0.5f, 1.2f)] private float _armReachShare = 0.85f;

        [Tooltip("How far a hand is held out from the body sideways, in meters. Keeps hands out of the torso.")]
        [SerializeField, Min(0.05f)] private float _handClearance = 0.4148f;

        // Рука короткая, и висящая прямо вниз кисть оказалась бы у пояса; кубику без локтя ломаться нечему.
        [Tooltip("How far below the shoulder a hand hangs while standing still, in meters.")]
        [SerializeField, Min(0f)] private float _handRestDrop = 0.12f;

        [Tooltip("How far the hanging arm swings back and forth around the shoulder, in degrees.")]
        [SerializeField, Range(0f, 90f)] private float _handSwingDegrees = 48f;

        [Tooltip("How much the swinging hand rises at the ends of its arc, as a share of the swing.")]
        [SerializeField, Range(0f, 1f)] private float _handArcRise = 0.45f;

        [Tooltip("Speed in meters per second at which the arm swing reaches full size.")]
        [SerializeField, Min(0.5f)] private float _handSwingFullSpeed = 6f;

        [Tooltip("How quickly a hand follows its target point, in seconds. Smaller follows faster.")]
        [SerializeField, Min(0.005f)] private float _handTimeConstant = 0.02f;

        [Tooltip("How far below the shoulder the running hand rides, as a share of arm length. Lower than the hanging pose on purpose: that is the bent elbow.")]
        [SerializeField, Range(0.1f, 1f)] private float _runHandDropShare = 0.66f;

        [Tooltip("How far ahead of the shoulder the running hand rides, as a share of arm length.")]
        [SerializeField, Range(0f, 1f)] private float _runHandForwardShare = 0.14f;

        [Tooltip("Forward and back travel of the running hand, as a share of arm length.")]
        [SerializeField, Range(0f, 1.5f)] private float _runSwingLengthShare = 0.32f;

        [Tooltip("Vertical travel of the running hand, as a share of arm length. Small: a pendulum arm reads as walking with straight arms.")]
        [SerializeField, Range(0f, 0.6f)] private float _runSwingRiseShare = 0.12f;

        [Tooltip("How far the running hand is drawn toward the middle of the body on the forward reach, as a share of arm length.")]
        [SerializeField, Range(0f, 0.8f)] private float _runSwingSidewaysShare = 0.18f;

        [Tooltip("How far the arms swing back while airborne, in degrees. Negative swings them forward.")]
        [SerializeField, Range(-60f, 60f)] private float _airArmSwingDegrees = -18f;

        [Tooltip("How far the arms spread out to the sides while airborne, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _airArmSpreadDegrees = 16f;

        [Tooltip("How far the arms spread out on landing, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _landingArmSpreadDegrees = 20f;

        [Tooltip("How far the hands rise while airborne, as a share of arm length.")]
        [SerializeField, Range(0f, 1f)] private float _airArmLiftShare = 0.26f;

        [Tooltip("How quickly the airborne arm pose blends in and out, in seconds.")]
        [SerializeField, Min(0.01f)] private float _airArmTimeConstant = 0.1f;

        /// <summary>Предельное расстояние от плеча до кисти, долей длины руки в позе покоя.</summary>
        public float ArmReachShare => _armReachShare;

        /// <summary>Наименьший отступ кости кисти от средней линии тела.</summary>
        /// <remarks>Зазор в целый воксель до бока торса: при двух миллиметрах части сливались и пересекались на крене.</remarks>
        public float HandClearance => _handClearance;

        public float HandRestDrop => _handRestDrop;

        /// <summary>Размах маха висящей руки вокруг плеча, градусы: дуга и даёт подъём кисти на махе.</summary>
        public float HandSwingDegrees => _handSwingDegrees;

        /// <summary>Доля подъёма кисти на концах дуги. Единица — честный маятник, ноль — плоский мах.</summary>
        /// <remarks>Маятник поднимает кисть на обоих концах, то есть дёргает её вверх вдвое чаще шагов; у человека это гасит локоть.</remarks>
        public float HandArcRise => _handArcRise;

        public float HandSwingFullSpeed => _handSwingFullSpeed;
        public float HandTimeConstant => _handTimeConstant;

        /// <summary>Насколько ниже плеча несётся кисть в движении, долей длины руки. Меньше единицы — согнутый локоть.</summary>
        public float RunHandDropShare => _runHandDropShare;

        public float RunHandForwardShare => _runHandForwardShare;

        /// <summary>Половина продольного хода кисти в движении, долей длины руки.</summary>
        public float RunSwingLengthShare => _runSwingLengthShare;

        /// <summary>Половина вертикального хода кисти в движении. Маленькая: ход читается горизонтальным.</summary>
        public float RunSwingRiseShare => _runSwingRiseShare;

        /// <summary>Половина поперечного хода: рука идёт по диагонали, а не по рельсу вдоль борта.</summary>
        public float RunSwingSidewaysShare => _runSwingSidewaysShare;

        /// <summary>Доворот рук назад в полёте. Отрицательный — вперёд.</summary>
        public float AirArmSwingDegrees => _airArmSwingDegrees;

        public float AirArmSpreadDegrees => _airArmSpreadDegrees;

        /// <summary>Разведение рук на приземлении. Гаснет вместе с приседом.</summary>
        public float LandingArmSpreadDegrees => _landingArmSpreadDegrees;

        /// <summary>Подъём кистей в воздухе, долей длины руки. Отдельно: разведение уводит вбок, а не вверх.</summary>
        public float AirArmLiftShare => _airArmLiftShare;

        public float AirArmTimeConstant => _airArmTimeConstant;
    }
}

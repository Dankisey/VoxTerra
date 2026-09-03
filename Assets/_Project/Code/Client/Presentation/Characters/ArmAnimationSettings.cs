using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Руки и кисти: поза стоя, поза на бегу и разведение в воздухе.</summary>
    /// <remarks>
    /// <b>У кисти две позы, и переключает их движение.</b> Стоя кисть висит на полной длине
    /// руки и качается вокруг плеча; в движении она несётся выше и впереди плеча, а ход
    /// задан смещениями в метрах. Между позами линейная смесь по скорости.
    ///
    /// Причина в том, что у маятника продольный ход неизбежно тянет за собой вертикальный,
    /// и движение снаружи читается как ходьба с прямыми руками; локтя, который гасит это
    /// у живого человека, в кадре нет.
    /// </remarks>
    [CreateAssetMenu(fileName = "ArmAnimationSettings", menuName = "CubePG/Characters/Animation/Arm Animation")]
    public sealed class ArmAnimationSettings : ScriptableObject
    {
        [Tooltip("How far a hand may leave its shoulder, as a share of arm length. Above that only the excess is trimmed.")]
        [SerializeField, Range(0.5f, 1.2f)] private float _armReachShare = 0.85f;

        [Tooltip("How far a hand is held out from the body sideways, in meters. Keeps hands out of the torso.")]
        [SerializeField, Min(0.05f)] private float _handClearance = 0.4148f;

        /// <remarks>
        /// На сколько кисти опущены ниже того места, куда дотягивается рука. Число нужно
        /// потому, что рука у персонажа короткая — 0.5 м при плече на 1.125, — и висящая
        /// прямо вниз кисть оказывается на 0.66 м, то есть у пояса. Кисти при этом кубики
        /// без локтя, и опустить их ниже длины руки можно: ломаться нечему.
        /// </remarks>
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

        /// <summary>Предельное расстояние от плеча до кисти, в долях длины руки в позе покоя.</summary>
        public float ArmReachShare => _armReachShare;

        /// <summary>
        /// Наименьший отступ кисти от средней линии тела.
        /// </summary>
        /// <remarks>
        /// Задаётся шириной торса. Отступ считается до <b>кости</b> кисти, а меш части
        /// каталог сдвигает наружу ещё на воксель: при 0.35 внутренняя грань кисти встаёт
        /// в 0.32 от средней линии, то есть в семи сантиметрах от бока торса (0.25).
        ///
        /// Прежние 0.3 давали зазор в два миллиметра — формально кисть в торс не входила,
        /// но на экране части просто сливались, а стоило корпусу качнуться на крене —
        /// и пересекались. Зазор в целый воксель убирает и то, и другое.
        /// </remarks>
        public float HandClearance => _handClearance;

        /// <summary>На сколько кисти опущены ниже достижимого рукой места.</summary>
        public float HandRestDrop => _handRestDrop;

        /// <summary>
        /// Размах маха рукой вокруг плеча на полной скорости, в градусах.
        /// </summary>
        /// <remarks>
        /// В градусах, а не в метрах, потому что кисть теперь ходит по дуге вокруг плеча,
        /// а не ездит прямым отрезком. Дуга и даёт подъём кисти на махе — ровно то, чего
        /// не хватало, чтобы рука перестала выглядеть камушком на верёвочке.
        /// </remarks>
        /// <summary>
        /// Насколько ниже плеча несётся кисть на бегу, долей длины руки.
        /// </summary>
        /// <remarks>
        /// Доля меньше единицы — это и есть согнутый локоть. Локтя в кадре нет, гнуть нечего,
        /// поэтому «рука согнута» выражается тем, что кисть не висит на полной длине,
        /// а несётся выше и ближе к телу. Отсюда же берётся вся разница между спокойным
        /// шагом и бегом: на шаге кисть висит маятником, на бегу — идёт почти горизонтально.
        /// </remarks>
        public float RunHandDropShare => _runHandDropShare;

        /// <summary>Насколько вперёд от плеча вынесена кисть на бегу, долей длины руки.</summary>
        public float RunHandForwardShare => _runHandForwardShare;

        /// <summary>Половина продольного хода кисти на бегу, долей длины руки.</summary>
        public float RunSwingLengthShare => _runSwingLengthShare;

        /// <summary>
        /// Половина вертикального хода кисти на бегу, долей длины руки.
        /// </summary>
        /// <remarks>
        /// Держится маленькой намеренно: ход кисти на бегу читается как горизонтальный,
        /// и вертикаль здесь только чтобы движение не выглядело линейкой.
        /// </remarks>
        public float RunSwingRiseShare => _runSwingRiseShare;

        /// <summary>
        /// Половина поперечного хода кисти на бегу, долей длины руки.
        /// </summary>
        /// <remarks>
        /// На выносе вперёд кисть подбирается к средней линии, на отмахе назад уходит наружу.
        /// Так рука идёт по диагонали, а не по рельсу вдоль борта — без этого бег со стороны
        /// читается как ходьба на месте. Зайти в торс кисть при этом всё равно не может:
        /// зазор проверяется последним и сильнее любой из этих долей.
        /// </remarks>
        public float RunSwingSidewaysShare => _runSwingSidewaysShare;

        public float HandSwingDegrees => _handSwingDegrees;

        /// <summary>
        /// Какая доля подъёма кисти на концах дуги остаётся.
        /// </summary>
        /// <remarks>
        /// Маятник вокруг неподвижного плеча поднимает кисть на <b>обоих</b> концах маха,
        /// то есть по вертикали она колеблется вдвое чаще, чем шагают ноги. Сзади продольного
        /// движения не видно вовсе — видно только это вертикальное дёрганье, и на приёмке
        /// оно и бросилось в глаза. У живого человека подъём гасит локоть; локтя у нас нет,
        /// поэтому гасим числом. Единица — честный маятник, ноль — плоский мах.
        /// </remarks>
        public float HandArcRise => _handArcRise;

        /// <summary>Скорость, на которой мах кистями выходит на полный размах.</summary>
        public float HandSwingFullSpeed => _handSwingFullSpeed;

        /// <summary>Время сглаживания кистей: они догоняют желаемую точку, а не прыгают в неё.</summary>
        public float HandTimeConstant => _handTimeConstant;

        /// <summary>Доворот обеих рук назад в полёте. Отрицательный уводит их за спину.</summary>
        public float AirArmSwingDegrees => _airArmSwingDegrees;

        /// <summary>Насколько шире разводятся руки в полёте.</summary>
        public float AirArmSpreadDegrees => _airArmSpreadDegrees;

        /// <summary>Насколько шире разводятся руки на приземлении. Гаснет вместе с приседом.</summary>
        public float LandingArmSpreadDegrees => _landingArmSpreadDegrees;

        /// <summary>Время, за которое руки переходят в «полётную» позу и обратно.</summary>
        /// <summary>
        /// Насколько выше несутся кисти в воздухе, долей длины руки.
        /// </summary>
        /// <remarks>
        /// Отдельное число, потому что разведение рук поднять кисти не может: оно уводит их
        /// вбок, а вверх — нет. В прыжке и в падении руки у живого человека идут и шире,
        /// и выше сразу, и без вертикали полёт читается как «стоит в воздухе».
        /// </remarks>
        public float AirArmLiftShare => _airArmLiftShare;

        public float AirArmTimeConstant => _airArmTimeConstant;
    }
}

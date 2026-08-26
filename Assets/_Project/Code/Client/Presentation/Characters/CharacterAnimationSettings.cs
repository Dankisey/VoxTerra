using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Числа процедурной анимации персонажа: стойка, шаг, воздух и сглаживание.
    /// </summary>
    /// <remarks>
    /// Всё здесь подбирается глазами и только глазами: «нога дёргается на границе шага»
    /// или «стопы складываются в линию» — это не ошибка в коде, а несогласованные числа.
    /// Поэтому они в ассете, а не в константах.
    ///
    /// Настройки клиентские: анимация не входит в симуляцию, по сети не едет и на сервере
    /// не читается. Длительности заданы в тиках, потому что тик — единица времени проекта,
    /// но сам шагатель идёт по кадрам: он рисует, а не считает игру.
    /// </remarks>
    [CreateAssetMenu(fileName = "CharacterAnimationSettings", menuName = "CubePG/Character Animation Settings")]
    public sealed class CharacterAnimationSettings : ScriptableObject
    {
        [Header("Стойка")]
        [SerializeField, Min(0.05f)] private float _stanceHalfWidth = 0.2f;
        [SerializeField, Min(0.01f)] private float _minFootSeparation = 0.14f;
        [SerializeField, Min(0.1f)] private float _maxFootSideways = 0.45f;

        [Header("Шаг")]
        [SerializeField, Range(0.5f, 8f)] private float _stepsPerSecond = 3.2f;
        [SerializeField, Min(0.05f)] private float _minStepLength = 0.12f;
        [SerializeField, Min(0.1f)] private float _maxStepReach = 0.9f;
        [SerializeField, Range(0f, 2f)] private float _stepLeadShare = 1f;
        [SerializeField, Min(1f)] private float _flightThresholdShare = 2f;

        [Header("Перенос")]
        [SerializeField, Range(0.05f, 0.9f)] private float _swingShare = 0.3f;
        [SerializeField, Range(1, 30)] private int _maxSwingTicks = 6;
        [SerializeField, Range(1, 30)] private int _minSwingTicks = 2;
        [SerializeField, Min(0f)] private float _swingArcHeight = 0.28f;

        [Header("Опора под ногой")]
        [SerializeField, Min(0f)] private float _maxFootGroundDrop = 0.4f;
        [SerializeField, Min(0f)] private float _maxFootRise = 0.2f;

        [Header("Поворот стопы")]
        [SerializeField, Range(5f, 90f)] private float _maxFootYawDrift = 30f;
        [SerializeField, Min(0f)] private float _footTurnLeadSeconds = 0.12f;
        [SerializeField, Range(0f, 60f)] private float _maxFootYawOffsetDegrees = 25f;

        [Header("Кисти")]
        [SerializeField, Min(0.05f)] private float _handSideOffset = 0.3f;
        [SerializeField, Min(0f)] private float _handHeight = 0.62f;
        [SerializeField, Min(0f)] private float _handSwingAmplitude = 0.22f;
        [SerializeField, Min(0.5f)] private float _handSwingFullSpeed = 6f;
        [SerializeField, Min(0.01f)] private float _handTimeConstant = 0.06f;

        [Header("Корпус")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.035f;
        [SerializeField, Range(0f, 20f)] private float _rollDegrees = 3f;
        [SerializeField, Min(0f)] private float _leanDegreesPerAcceleration = 0.5f;
        [SerializeField, Range(0f, 30f)] private float _maxLeanDegrees = 12f;
        [SerializeField, Min(0.01f)] private float _leanTimeConstant = 0.12f;

        [Header("Голова")]
        [SerializeField, Range(0f, 90f)] private float _maxHeadYawDegrees = 70f;
        [SerializeField, Range(0f, 80f)] private float _maxHeadPitchDegrees = 45f;
        [SerializeField, Min(0.01f)] private float _headTimeConstant = 0.12f;

        [Header("Клип-пробник")]
        [SerializeField] private string _clipStateName = "SwordSwing";
        [SerializeField, Min(1)] private int _clipTicks = 30;

        [Header("Приземление")]
        [SerializeField, Min(0f)] private float _landingCrouchPerFallSpeed = 0.012f;
        [SerializeField, Min(0f)] private float _maxLandingCrouch = 0.14f;
        [SerializeField, Min(0.01f)] private float _crouchRecoverySeconds = 0.22f;

        [Header("Поиск опоры")]
        [SerializeField, Min(0f)] private float _groundProbeUp = 0.05f;
        [SerializeField, Min(0.1f)] private float _groundProbeDown = 1.2f;

        [Header("Носок")]
        [SerializeField, Range(0f, 80f)] private float _airToePitchDegrees = 35f;
        [SerializeField, Range(0f, 80f)] private float _pushOffPitchDegrees = 22f;
        [SerializeField, Min(0.01f)] private float _pitchTimeConstant = 0.05f;

        [Header("Воздух и сглаживание")]
        [SerializeField, Min(0f)] private float _airTuck = 0.18f;
        [SerializeField, Min(0.1f)] private float _maxAirFootDistance = 0.55f;
        [SerializeField, Min(0.01f)] private float _chaseTimeConstant = 0.07f;
        [SerializeField, Min(0.1f)] private float _teleportThreshold = 1f;

        /// <summary>
        /// Половина ширины стойки: насколько стопы разведены в стороны от центра тела.
        /// </summary>
        /// <remarks>
        /// Число независимое, а не взятое из арматуры: полуширина — это ощущение походки,
        /// а арматура задаёт только высоту щиколотки.
        ///
        /// Перешаг при развороте на месте на неё <b>не опирается</b>, и это сознательно.
        /// Сначала опирался — разворот сдвигает дом ровно на две полуширины, — и первая же
        /// правка порога шага с 0.35 на 0.4 сделала <c>2 × 0.2</c> ровно равным порогу,
        /// после чего перешаг тихо перестал случаться. Теперь за разворот отвечает отдельный
        /// триггер по углу.
        /// </remarks>
        public float StanceHalfWidth => _stanceHalfWidth;

        /// <summary>
        /// Насколько близко к средней линии тела разрешено ставить стопу.
        /// </summary>
        /// <remarks>
        /// Каждой стопе отведена своя половина под телом, и цель шага в чужую половину
        /// не заходит никогда. Без этой границы стопы при развороте сходятся к средней линии
        /// и складываются в одну прямую — не пересекаясь, но выглядя сломанно.
        /// </remarks>
        public float MinFootSeparation => _minFootSeparation;

        /// <summary>Насколько далеко в сторону от тела разрешено уводить стопу.</summary>
        public float MaxFootSideways => _maxFootSideways;

        /// <summary>
        /// Желаемая частота шагов на двоих: сколько раз в секунду любая из стоп встаёт.
        /// </summary>
        /// <remarks>
        /// <b>Главное число походки, и считается от него всё остальное.</b> Раньше отсюда
        /// считался порог шага фиксированным расстоянием — и на бегу получалось семенение:
        /// длина шага не росла со скоростью, а частота росла. Теперь наоборот: частота задана,
        /// длина шага выводится из неё и скорости.
        ///
        /// Живой ориентир — около 180 шагов в минуту, то есть три в секунду.
        /// </remarks>
        public float StepsPerSecond => _stepsPerSecond;

        /// <summary>Наименьшая половина шага: ниже неё стопа не перешагивает.</summary>
        /// <remarks>
        /// Нужна на очень малых скоростях: длина шага, выведенная из скорости, там уходит
        /// в ноль, и стопа начала бы перешагивать от любого шевеления.
        /// </remarks>
        public float MinStepLength => _minStepLength;

        /// <summary>
        /// Насколько далеко от дома разрешено ставить стопу.
        /// </summary>
        /// <remarks>
        /// Предел выноса: при беге 6 м/с вынос по скорости легко даёт больше метра, и стопа
        /// уезжает вперёд так, что персонаж выглядит догоняющим собственные ноги.
        /// </remarks>
        public float MaxStepReach => _maxStepReach;

        /// <summary>
        /// Насколько далеко вперёд по скорости ставится цель переноса, в долях пути,
        /// который тело пройдёт за перенос.
        /// </summary>
        public float StepLeadShare => _stepLeadShare;

        /// <summary>
        /// Во сколько порогов шага стопа должна отстать, чтобы ей разрешили пойти в перенос,
        /// пока другая ещё в переносе.
        /// </summary>
        /// <remarks>
        /// Обычно обе ноги одновременно в переносе быть не могут. Но на бегу фаза полёта —
        /// нормальное явление, и без этого послабления отставшая стопа стоит и ждёт своей
        /// очереди, растягиваясь за телом.
        /// </remarks>
        public float FlightThresholdShare => _flightThresholdShare;

        /// <summary>Какую долю шагового периода занимает перенос.</summary>
        /// <remarks>
        /// Треть периода — обычная пропорция живой походки: нога больше стоит, чем летит.
        /// Больше половины означало бы, что обе ноги в воздухе одновременно.
        /// </remarks>
        public float SwingShare => _swingShare;

        /// <summary>Предельная длительность переноса в тиках.</summary>
        public int MaxSwingTicks => _maxSwingTicks;

        /// <summary>Наименьшая длительность переноса в тиках.</summary>
        public int MinSwingTicks => _minSwingTicks;

        /// <summary>Высота дуги, по которой стопа переносится.</summary>
        public float SwingArcHeight => _swingArcHeight;

        /// <summary>
        /// Насколько ниже опоры под телом разрешено искать опору под стопой.
        /// </summary>
        /// <remarks>
        /// Персонаж, стоящий на краю блока, обеими стопами стоит на <b>этом же</b> блоке —
        /// иначе одна нога проваливается на уступ ниже и получается шпагат. Дом стопы,
        /// у которого опора ниже предела, подтягивается к телу, пока не найдётся опора
        /// на уровне тела.
        /// </remarks>
        public float MaxFootGroundDrop => _maxFootGroundDrop;

        /// <summary>
        /// Насколько курс корпуса может уйти от курса стопы, прежде чем стопа перешагнёт.
        /// </summary>
        /// <remarks>
        /// Второй триггер шага рядом с отходом от дома, и он нужен именно для разворота
        /// на месте: там тело крутится, а расстояние до дома почти не меняется. Без него
        /// перешаг зависел бы от того, что две полуширины стойки больше порога шага, —
        /// связь неочевидная и ломкая, на ней я уже один раз наступил.
        /// </remarks>
        public float MaxFootYawDrift => _maxFootYawDrift;

        /// <summary>
        /// На сколько секунд вперёд стопа доворачивается по скорости разворота корпуса.
        /// </summary>
        /// <remarks>
        /// Стопа, поставленная строго по курсу корпуса, при развороте выглядит приклеенной.
        /// Небольшой доворот в сторону разворота читается как «персонаж собирается повернуть».
        /// </remarks>
        public float FootTurnLeadSeconds => _footTurnLeadSeconds;

        /// <summary>Предел доворота стопы относительно курса корпуса.</summary>
        public float MaxFootYawOffsetDegrees => _maxFootYawOffsetDegrees;

        /// <summary>Насколько кисти отведены в стороны от центра тела.</summary>
        /// <remarks>
        /// Кисти в позе покоя висят по бокам, а не торчат в стороны на уровне плеч: арматура
        /// стоит в T-позе, и без явной постановки персонаж выглядит пугалом.
        /// </remarks>
        public float HandSideOffset => _handSideOffset;

        /// <summary>Высота кистей над ступнями в покое.</summary>
        public float HandHeight => _handHeight;

        /// <summary>Размах маха кистями вперёд-назад на полной скорости.</summary>
        /// <remarks>
        /// Кисти ходят в противофазе ногам. Без маха бег читается как скольжение туловища:
        /// ноги мелькают, а руки висят.
        /// </remarks>
        public float HandSwingAmplitude => _handSwingAmplitude;

        /// <summary>Скорость, на которой мах кистями выходит на полный размах.</summary>
        public float HandSwingFullSpeed => _handSwingFullSpeed;

        /// <summary>Время сглаживания кистей: они догоняют желаемую точку, а не прыгают в неё.</summary>
        public float HandTimeConstant => _handTimeConstant;

        /// <summary>Размах покачивания корпуса по вертикали за шаг.</summary>
        public float BobHeight => _bobHeight;

        /// <summary>Крен корпуса от фазы шага.</summary>
        public float RollDegrees => _rollDegrees;

        /// <summary>Наклон корпуса на каждую единицу ускорения.</summary>
        /// <remarks>
        /// Вперёд при разгоне, назад при торможении. Это то, что отличает «персонаж поехал»
        /// от «персонажа потащили»: масса читается именно наклоном.
        /// </remarks>
        public float LeanDegreesPerAcceleration => _leanDegreesPerAcceleration;

        /// <summary>Предел наклона корпуса.</summary>
        public float MaxLeanDegrees => _maxLeanDegrees;

        /// <summary>Время сглаживания наклона.</summary>
        public float LeanTimeConstant => _leanTimeConstant;

        /// <summary>
        /// Предельный доворот головы относительно курса корпуса.
        /// </summary>
        /// <remarks>
        /// Ограничение нужно затем, что взгляд от корпуса не отстаёт только при движении:
        /// стоя на месте, игрок может крутить мышью в пределах мёртвой зоны доворота,
        /// а после большого разворота корпус останавливается, не догнав взгляд. Без предела
        /// голова уходила бы за спину.
        /// </remarks>
        public float MaxHeadYawDegrees => _maxHeadYawDegrees;

        /// <summary>
        /// Предельный наклон головы вверх и вниз.
        /// </summary>
        /// <remarks>
        /// Меньше, чем разрешено камере (−75°…+80°): камера облетает персонажа сверху,
        /// а шея так не гнётся. Голова просто перестаёт следовать за камерой в крайних
        /// положениях — это лучше, чем голова, вывернутая на спину.
        /// </remarks>
        public float MaxHeadPitchDegrees => _maxHeadPitchDegrees;

        /// <summary>Время, за которое голова доворачивается к взгляду.</summary>
        /// <remarks>
        /// У зрителя чужого персонажа угол взгляда приезжает синхронизируемым полем, то есть
        /// ступеньками; сглаживание превращает их в поворот. Своему персонажу оно тоже нужно —
        /// голова, привязанная к мыши жёстко, дёргается вместе с ней.
        /// </remarks>
        public float HeadTimeConstant => _headTimeConstant;

        /// <summary>
        /// Имя состояния в контроллере аниматора, которое сэмплирует шагатель.
        /// </summary>
        /// <remarks>
        /// Одно состояние и ни одного перехода — стейт-машина в проекте не используется:
        /// какую фазу показывать, решает симуляция номером тика, а не граф переходов.
        /// В вехе M5 здесь появится выбор состояния по фазе удара, а способ остаётся тем же.
        /// </remarks>
        public string ClipStateName => _clipStateName;

        /// <summary>Длительность клипа в тиках. По ней считается позиция внутри него.</summary>
        /// <remarks>
        /// В тиках, а не в секундах, потому что фазы удара в M5 задаются тиками; клип обязан
        /// лежать на той же оси, иначе окно попадания и картинка разъедутся.
        /// </remarks>
        public int ClipTicks => _clipTicks;

        /// <summary>Насколько глубоко таз приседает на каждую единицу скорости падения.</summary>
        public float LandingCrouchPerFallSpeed => _landingCrouchPerFallSpeed;

        /// <summary>Предельная глубина приседа при приземлении.</summary>
        public float MaxLandingCrouch => _maxLandingCrouch;

        /// <summary>За сколько секунд присед распрямляется.</summary>
        public float CrouchRecoverySeconds => _crouchRecoverySeconds;

        /// <summary>Насколько выше опоры под телом разрешено ставить стопу.</summary>
        /// <remarks>
        /// Пара к <see cref="MaxFootGroundDrop"/>: подниматься стопе тоже нельзя куда попало.
        /// Без этого предела стопа заезжала на потолок над головой — щуп опоры находил его
        /// как «землю».
        /// </remarks>
        public float MaxFootRise => _maxFootRise;

        /// <summary>
        /// Насколько выше точки поиска смотрит щуп опоры. Почти ноль, и это важно.
        /// </summary>
        /// <remarks>
        /// Щуп идёт сверху вниз и берёт первый твёрдый блок. Смотреть вверх дальше чем
        /// на волосок — значит найти <b>потолок</b> и поставить стопу на него: именно так
        /// ноги уезжали на уровень головы. Подъём на ступеньку от этого не страдает: тело
        /// поднимается первым, дом стопы едет вместе с телом, и щуп находит верх ступеньки,
        /// идя вниз от уровня тела.
        /// </remarks>
        public float GroundProbeUp => _groundProbeUp;

        /// <summary>Насколько ниже точки поиска смотрит щуп опоры.</summary>
        public float GroundProbeDown => _groundProbeDown;

        /// <summary>Угол носка вниз в воздухе.</summary>
        /// <remarks>
        /// Носок вниз в полёте — это то, что делает прыжок читаемым: стопа, висящая плашмя,
        /// выглядит отключённой от тела.
        /// </remarks>
        public float AirToePitchDegrees => _airToePitchDegrees;

        /// <summary>Угол носка вниз в начале переноса — отталкивание.</summary>
        /// <remarks>
        /// Стопа уходит в перенос «с носка» и приземляется плашмя: угол берётся наибольшим
        /// в момент отрыва и сходит к нулю к постановке.
        /// </remarks>
        public float PushOffPitchDegrees => _pushOffPitchDegrees;

        /// <summary>Время, за которое носок доворачивается к нужному углу.</summary>
        /// <remarks>
        /// Носок сглаживается всегда, включая опорную стопу: «возвращать мягко при
        /// приземлении» — это именно про него. Позиция опорной стопы при этом остаётся
        /// точной, сглаживается только угол.
        /// </remarks>
        public float PitchTimeConstant => _pitchTimeConstant;

        /// <summary>На сколько стопы поджимаются к телу, когда опоры под ними нет.</summary>
        public float AirTuck => _airTuck;

        /// <summary>
        /// Предельное расстояние от тела до стопы в воздухе.
        /// </summary>
        /// <remarks>
        /// В момент отрыва стопы остаются там, где стояли, и тело уходит вверх — без предела
        /// ноги растягиваются за телом на метр, и сглаживание тут не помогает, потому что
        /// сглаживает оно путь, а не длину. Предел просто не даёт стопе оказаться дальше.
        /// </remarks>
        public float MaxAirFootDistance => _maxAirFootDistance;

        /// <summary>
        /// Время сглаживания, за которое стопа догоняет желаемую точку в воздухе
        /// и при приземлении.
        /// </summary>
        /// <remarks>
        /// Прыжок и приземление — это смена режима, а не шаг, и раньше стопа в этот момент
        /// телепортировалась: к телу при отрыве и к полу при касании. Сглаживание убирает
        /// оба скачка, не задевая главного правила: <b>опорная стопа не сглаживается вовсе</b>,
        /// иначе вернётся проскальзывание.
        /// </remarks>
        public float ChaseTimeConstant => _chaseTimeConstant;

        /// <summary>
        /// Смещение корня за кадр, после которого постановка сбрасывается целиком.
        /// </summary>
        /// <remarks>
        /// Телепорт, респавн и коррекция предсказания выглядят для отображения одинаково:
        /// тело оказалось не там, где было. Без сброса стопы останутся стоять в старой точке
        /// и растянутся за телом.
        /// </remarks>
        public float TeleportThreshold => _teleportThreshold;
    }
}

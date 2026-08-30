using UnityEngine;
using UnityEngine.Serialization;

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
    /// <b>Пределы конечностей задаются долями, а не метрами.</b> Вылет стопы и длина руки
    /// выводятся из позы покоя арматуры (см. <see cref="CharacterProportions"/>), потому что
    /// это размеры персонажа, а не ощущение. Заданные метрами, они молча разъезжались
    /// с арматурой: у персонажа таз стоит на 0.31 м, а вылету стопы было разрешено 0.8 —
    /// втрое больше собственной ноги, и снаружи это выглядело как отставание ног от тела.
    ///
    /// Настройки клиентские: анимация не входит в симуляцию, по сети не едет и на сервере
    /// не читается.
    /// </remarks>
    [CreateAssetMenu(fileName = "CharacterAnimationSettings", menuName = "CubePG/Character Animation Settings")]
    public sealed class CharacterAnimationSettings : ScriptableObject
    {
        [Header("Стойка")]
        [SerializeField, Min(0.05f)] private float _stanceHalfWidth = 0.2f;
        [SerializeField, Min(0.01f)] private float _minFootSeparation = 0.38f;
        [SerializeField, Min(0.1f)] private float _maxFootSideways = 0.65f;

        [Header("Пределы конечностей, в долях")]
        [SerializeField, Range(0.5f, 2.5f)] private float _legReachShare = 1.85f;
        [SerializeField, Range(0.05f, 0.9f)] private float _footClearanceShare = 0.35f;
        [SerializeField, Range(0.5f, 1.2f)] private float _armReachShare = 0.85f;
        [SerializeField, Min(0.05f)] private float _handClearance = 0.35f;

        /// <remarks>
        /// На сколько кисти опущены ниже того места, куда дотягивается рука. Число нужно
        /// потому, что рука у персонажа короткая — 0.5 м при плече на 1.125, — и висящая
        /// прямо вниз кисть оказывается на 0.66 м, то есть у пояса. Кисти при этом кубики
        /// без локтя, и опустить их ниже длины руки можно: ломаться нечему.
        /// </remarks>
        [SerializeField, Min(0f)] private float _handRestDrop = 0.12f;

        [Header("Шаг")]
        [SerializeField, Range(2f, 20f)] private float _maxStepsPerSecond = 12f;
        [SerializeField, Range(0.3f, 1f)] private float _stepReachUseShare = 0.8f;
        [SerializeField, Range(0.2f, 4f)] private float _minStepsPerSecond = 1.2f;
        [SerializeField, Min(0.02f)] private float _minStepLength = 0.08f;
        [SerializeField, Range(0f, 2f)] private float _stepLeadShare = 1f;
        [SerializeField, Min(1f)] private float _flightThresholdShare = 2f;

        [Header("Перенос")]
        [SerializeField, Range(0.05f, 0.9f)] private float _swingShare = 0.35f;
        [SerializeField, Range(1, 30)] private int _maxSwingTicks = 6;
        [SerializeField, Range(1, 30)] private int _minSwingTicks = 2;
        [SerializeField, Min(0f)] private float _swingArcHeight = 0.08f;

        [Header("Опора под ногой")]
        [SerializeField, Min(0f)] private float _maxFootGroundDrop = 0.06f;
        [SerializeField, Min(0f)] private float _maxFootRise = 0.1f;
        [SerializeField, Min(0.005f)] private float _groundSettleTimeConstant = 0.04f;

        [Header("Поворот стопы")]
        [SerializeField, Range(5f, 90f)] private float _maxFootYawDrift = 30f;
        [SerializeField, Min(0f)] private float _footTurnLeadSeconds = 0.12f;
        [SerializeField, Range(0f, 60f)] private float _maxFootYawOffsetDegrees = 25f;

        [Header("Кисти")]
        [SerializeField, Range(0f, 90f)] private float _handSwingDegrees = 48f;
        [SerializeField, Range(0f, 1f)] private float _handArcRise = 0.45f;
        [SerializeField, Min(0.5f)] private float _handSwingFullSpeed = 6f;
        [SerializeField, Min(0.005f)] private float _handTimeConstant = 0.02f;

        [Header("Кисти на бегу")]
        [SerializeField, Range(0.1f, 1f)] private float _runHandDropShare = 0.66f;
        [SerializeField, Range(0f, 1f)] private float _runHandForwardShare = 0.14f;
        [SerializeField, Range(0f, 1.5f)] private float _runSwingLengthShare = 0.32f;
        [SerializeField, Range(0f, 0.6f)] private float _runSwingRiseShare = 0.12f;
        [SerializeField, Range(0f, 0.8f)] private float _runSwingSidewaysShare = 0.18f;

        [Header("Руки в воздухе и при ударе")]
        [SerializeField, Range(-60f, 60f)] private float _airArmSwingDegrees = -18f;
        [SerializeField, Range(0f, 60f)] private float _airArmSpreadDegrees = 16f;
        [SerializeField, Range(0f, 60f)] private float _landingArmSpreadDegrees = 20f;
        [SerializeField, Range(0f, 1f)] private float _airArmLiftShare = 0.26f;
        [SerializeField, Min(0.01f)] private float _airArmTimeConstant = 0.1f;

        [Header("Дыхание в покое")]
        [SerializeField, Min(0.5f)] private float _breathSeconds = 4f;
        [SerializeField, Min(0f)] private float _breathHeight = 0.012f;
        [SerializeField, Range(0f, 0.3f)] private float _breathHandLiftShare = 0.05f;

        [Header("Отрыв от земли")]
        [SerializeField, Range(0f, 30f)] private float _jumpRollDegrees = 4f;
        [SerializeField, Min(0.01f)] private float _jumpRollTimeConstant = 0.22f;

        [Header("Корпус")]
        [SerializeField, Min(0f)] private float _bobHeight = 0.05f;
        [SerializeField, Range(0f, 20f)] private float _rollDegrees = 5f;
        [SerializeField, Min(0.01f)] private float _swayTimeConstant = 0.09f;
        [SerializeField, Range(0f, 30f)] private float _runLeanDegrees = 15f;
        [SerializeField, Min(0f)] private float _leanDegreesPerAcceleration = 0.5f;
        [SerializeField, Range(0f, 40f)] private float _maxLeanDegrees = 22f;
        [SerializeField, Min(0.01f)] private float _leanTimeConstant = 0.1f;

        [Header("Голова")]
        [SerializeField, Range(0f, 90f)] private float _maxHeadYawDegrees = 70f;
        [SerializeField, Range(0f, 80f)] private float _maxHeadPitchDegrees = 45f;
        [SerializeField, Min(0.01f)] private float _headTimeConstant = 0.12f;

        [Header("Рывок")]
        [SerializeField, Range(0f, 45f)] private float _dodgeLeanDegrees = 18f;
        [SerializeField, Min(0f)] private float _dodgeHandTrail = 0.16f;
        [SerializeField, Min(0f)] private float _dodgeFootTrail = 0.2f;
        [SerializeField, Min(0.01f)] private float _dodgePoseTimeConstant = 0.04f;

        [Header("Клипы")]
        [SerializeField] private string _clipStateName = "SwordSwing";
        [SerializeField, Min(1)] private int _clipTicks = 30;
        [SerializeField, Min(0)] private int _clipBlendInTicks = 2;
        [SerializeField, Min(0)] private int _clipBlendOutTicks = 3;

        [Header("Удары")]
        [SerializeField, Min(1)] private int _strikeReleaseTicks = 5;

        [Header("Стойка лучника")]
        [SerializeField, Range(0f, 90f)] private float _aimStanceDegrees = 90f;
        [SerializeField, Min(0.01f)] private float _aimStanceTimeConstant = 0.12f;

        [Header("Присед")]
        [SerializeField, FormerlySerializedAs("_maxLandingCrouch"), Min(0f)] private float _maxCrouch = 0.12f;
        [SerializeField, Min(0f)] private float _landingCrouchPerFallSpeed = 0.014f;
        [SerializeField, Min(0.01f)] private float _crouchRecoverySeconds = 0.28f;

        [Header("Поиск опоры")]
        [SerializeField, Min(0f)] private float _groundProbeUp = 0.05f;
        [SerializeField, Min(0.1f)] private float _groundProbeDown = 1.2f;

        [Header("Носок")]
        [SerializeField, Range(0f, 80f)] private float _airToePitchDegrees = 35f;
        [SerializeField, Range(0f, 80f)] private float _pushOffPitchDegrees = 22f;
        [SerializeField, Min(0.01f)] private float _pitchTimeConstant = 0.08f;

        [Header("Воздух и сглаживание")]
        [SerializeField, Range(0.1f, 1f)] private float _airTuckShare = 0.72f;
        [SerializeField, Min(0.01f)] private float _chaseTimeConstant = 0.07f;
        [SerializeField, Min(0.1f)] private float _teleportThreshold = 1f;

        /// <summary>
        /// Половина ширины стойки: насколько стопы разведены в стороны от центра тела.
        /// </summary>
        /// <remarks>
        /// Число независимое, а не взятое из арматуры: полуширина — это ощущение походки,
        /// а арматура задаёт только высоты суставов.
        /// </remarks>
        public float StanceHalfWidth => _stanceHalfWidth;

        /// <summary>
        /// Насколько близко к соседней стопе разрешено ставить стопу.
        /// </summary>
        /// <remarks>
        /// Граница проходит <b>по второй стопе</b>, а не по средней линии тела. По средней
        /// линии она стояла раньше — и делала ходьбу боком невозможной: отставшей ноге
        /// запрещалось пересечь центр, то есть догнать тело она не могла в принципе.
        ///
        /// <b>Число близко к полной ширине стойки, и это оно и задаёт приставной шаг.</b>
        /// Ведущая нога отходит вбок до предела, а отставшей разрешено подойти к ней
        /// не ближе этого — то есть она приземляется примерно под среднюю линию тела,
        /// а не вплотную к соседке. С маленьким разведением обе стопы целились почти
        /// в одну точку и на экране сливались. Больше полной ширины стойки задавать нельзя:
        /// столько между стопами в покое, и страховка от слияния начала бы растаскивать
        /// стоящего персонажа.
        /// </remarks>
        public float MinFootSeparation => _minFootSeparation;

        /// <summary>Насколько далеко в сторону от тела разрешено уводить стопу.</summary>
        public float MaxFootSideways => _maxFootSideways;

        /// <summary>
        /// Предельное расстояние от таза до щиколотки, в долях высоты таза.
        /// </summary>
        /// <remarks>
        /// Это и есть «длина ноги» с точки зрения анимации. Чуть больше единицы: конечности
        /// у персонажа плавающие, невидимой ноге позволено слегка вытягиваться. Отсюда
        /// выводится и длина шага — настройкой она больше не задаётся.
        /// </remarks>
        public float LegReachShare => _legReachShare;

        /// <summary>
        /// Насколько ниже таза обязана оставаться щиколотка, в долях высоты таза.
        /// </summary>
        /// <remarks>
        /// Правило пользователя: ноги всегда ниже тела. Держится безусловно, в любом режиме.
        /// </remarks>
        public float FootClearanceShare => _footClearanceShare;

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
        /// Предельная частота шагов на двоих: сколько раз в секунду любая из стоп встаёт.
        /// </summary>
        /// <remarks>
        /// <b>Это потолок, а не желаемая частота.</b> Частота выводится из скорости и длины
        /// шага: длину задаёт анатомия и она не тянется, значит чтобы ехать быстрее, надо
        /// шагать чаще. Раньше было наоборот — частота задана, длина выводится, — и на бегу
        /// требовался вылет стопы в 1.3 м при ноге в 0.19 м.
        ///
        /// Упёрлись в потолок — разницу гасит ограничение вылета, то есть опорная стопа
        /// начинает скользить. Это сознательный размен: проскальзывание читается лучше,
        /// чем нога, растянутая за спину.
        /// </remarks>
        public float MaxStepsPerSecond => _maxStepsPerSecond;

        /// <summary>Наименьшая частота шагов: ниже неё стопа не переставляется даже на ползущей скорости.</summary>
        public float MinStepsPerSecond => _minStepsPerSecond;

        /// <summary>
        /// Какую часть вылета ноги походке разрешено занимать.
        /// </summary>
        /// <remarks>
        /// Единица означала бы, что в момент отрыва стопа висит ровно на пределе длины ноги —
        /// и любое ожидание (соседка ещё в переносе, не вышел запрет на частый шаг) выносит
        /// её за предел, после чего ограничение вылета тащит её за тазом. Снаружи это
        /// выглядит как опорная нога, скользящая по земле со скоростью тела.
        /// </remarks>
        public float StepReachUseShare => _stepReachUseShare;

        /// <summary>Наименьшая половина шага: ниже неё стопа не перешагивает.</summary>
        public float MinStepLength => _minStepLength;

        /// <summary>
        /// Насколько далеко вперёд по скорости ставится цель переноса, в долях пути,
        /// который тело пройдёт за перенос.
        /// </summary>
        public float StepLeadShare => _stepLeadShare;

        /// <summary>
        /// Во сколько порогов шага стопа должна отстать, чтобы ей разрешили пойти в перенос,
        /// пока другая ещё в переносе.
        /// </summary>
        public float FlightThresholdShare => _flightThresholdShare;

        /// <summary>Какую долю шагового периода занимает перенос.</summary>
        public float SwingShare => _swingShare;

        /// <summary>Предельная длительность переноса в тиках.</summary>
        public int MaxSwingTicks => _maxSwingTicks;

        /// <summary>Наименьшая длительность переноса в тиках.</summary>
        public int MinSwingTicks => _minSwingTicks;

        /// <summary>Высота дуги, по которой стопа переносится.</summary>
        /// <remarks>
        /// Соразмерна ноге, а не росту: 0.28 при ноге в 0.19 м — это подъём колена выше таза,
        /// и выглядело это как марш на месте.
        /// </remarks>
        public float SwingArcHeight => _swingArcHeight;

        /// <summary>
        /// Насколько ниже опоры под телом разрешено искать опору под стопой.
        /// </summary>
        /// <remarks>
        /// Персонаж, стоящий на краю блока, обеими стопами стоит на <b>этом же</b> блоке —
        /// иначе одна нога проваливается на уступ ниже и получается шпагат. Число обязано
        /// быть соразмерно ноге: 0.4 при высоте таза 0.31 разрешало стопе уйти ниже таза
        /// почти на две своих длины.
        /// </remarks>
        public float MaxFootGroundDrop => _maxFootGroundDrop;

        /// <summary>
        /// Насколько курс корпуса может уйти от курса стопы, прежде чем стопа перешагнёт.
        /// </summary>
        public float MaxFootYawDrift => _maxFootYawDrift;

        /// <summary>На сколько секунд вперёд стопа доворачивается по скорости разворота корпуса.</summary>
        public float FootTurnLeadSeconds => _footTurnLeadSeconds;

        /// <summary>Предел доворота стопы относительно курса корпуса.</summary>
        public float MaxFootYawOffsetDegrees => _maxFootYawOffsetDegrees;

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

        /// <summary>
        /// Предельная глубина любого приседа относительно позы покоя: и процедурного,
        /// и записанного в клипе.
        /// </summary>
        public float MaxCrouch => _maxCrouch;

        /// <summary>Насколько глубоко таз приседает на каждую единицу скорости падения.</summary>
        public float LandingCrouchPerFallSpeed => _landingCrouchPerFallSpeed;

        /// <summary>За сколько секунд присед распрямляется.</summary>
        public float CrouchRecoverySeconds => _crouchRecoverySeconds;

        /// <summary>Насколько выше опоры под телом разрешено ставить стопу.</summary>
        public float MaxFootRise => _maxFootRise;

        /// <summary>
        /// Время, за которое опорная стопа оседает по высоте на найденную опору.
        /// </summary>
        /// <remarks>
        /// Точка постановки берётся от сглаженного графического объекта, а он в момент
        /// касания земли ещё не осел. Без осадки стопа встаёт на пару сантиметров выше
        /// и остаётся так стоять до следующего шага — опорная нога по построению
        /// не пересчитывается. Правится при этом только высота отрисовки, поэтому
        /// проскальзывания это не возвращает.
        /// </remarks>
        public float GroundSettleTimeConstant => _groundSettleTimeConstant;

        /// <summary>
        /// Насколько выше точки поиска смотрит щуп опоры. Почти ноль, и это важно.
        /// </summary>
        /// <remarks>
        /// Щуп идёт сверху вниз и берёт первый твёрдый блок. Смотреть вверх дальше чем
        /// на волосок — значит найти <b>потолок</b> и поставить стопу на него.
        /// </remarks>
        public float GroundProbeUp => _groundProbeUp;

        /// <summary>
        /// Насколько ниже точки поиска смотрит щуп опоры.
        /// </summary>
        /// <remarks>
        /// Щуп ищет <b>высоту опоры</b>, и только её. Признак «персонаж в воздухе» по нему
        /// больше не выводится: щуп в 1.2 м объявлял приземление за метр с лишним до касания,
        /// и присед успевал распрямиться ещё в полёте. Флаг земли теперь приходит
        /// из симуляции.
        /// </remarks>
        public float GroundProbeDown => _groundProbeDown;

        /// <summary>Угол носка вниз в воздухе.</summary>
        public float AirToePitchDegrees => _airToePitchDegrees;

        /// <summary>Угол носка вниз в начале переноса — отталкивание.</summary>
        public float PushOffPitchDegrees => _pushOffPitchDegrees;

        /// <summary>Время, за которое носок доворачивается к нужному углу.</summary>
        public float PitchTimeConstant => _pitchTimeConstant;

        /// <summary>
        /// Насколько стопы поджимаются под таз в полёте, в долях длины ноги.
        /// </summary>
        /// <remarks>
        /// Считается <b>от таза</b>, а не от дома стопы. От дома оно считалось раньше —
        /// а в полёте дом вырождается в точку на уровне ступней, и поджатие «вверх от дома»
        /// заносило стопу выше таза. Ровно это и было видно на приёмке в падении.
        /// </remarks>
        public float AirTuckShare => _airTuckShare;

        /// <summary>Время сглаживания, за которое стопа догоняет желаемую точку в воздухе.</summary>
        public float ChaseTimeConstant => _chaseTimeConstant;

        /// <summary>Смещение корня за кадр, после которого постановка сбрасывается целиком.</summary>
        public float TeleportThreshold => _teleportThreshold;
    }
}

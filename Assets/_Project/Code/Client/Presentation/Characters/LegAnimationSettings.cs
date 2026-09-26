using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Ноги и стопы: стойка, шаг, перенос, поиск опоры и носок.</summary>
    /// <remarks>
    /// <b>Длина шага — это анатомия, а частота идёт следом.</b> Вылет ноги выводится из
    /// высоты таза, и частота считается из него, а не наоборот: поднимешь таз — походка
    /// замедлится сама. Период при этом отсчитывается от опоры, а не от всего цикла:
    /// в переносе стопа летит по воздуху и вылет не тратит.
    /// </remarks>
    [CreateAssetMenu(fileName = "LegAnimationSettings", menuName = "CubePG/Characters/Animation/Leg Animation")]
    public sealed class LegAnimationSettings : ScriptableObject
    {
        [Tooltip("Half the distance between the feet when standing still, in meters.")]
        [SerializeField, Min(0.05f)] private float _stanceHalfWidth = 0.237f;

        [Tooltip("Closest the two feet may ever come to each other, in meters. Keeps them from crossing.")]
        [SerializeField, Min(0.01f)] private float _minFootSeparation = 0.4504f;

        [Tooltip("How far a foot may stand out to the side of the hip, in meters.")]
        [SerializeField, Min(0.1f)] private float _maxFootSideways = 0.7704f;

        [Tooltip("How far a foot may leave its hip, as a share of leg length. Above one the leg is straight and the step stops growing.")]
        [SerializeField, Range(0.5f, 2.5f)] private float _legReachShare = 1.85f;

        [Tooltip("How high a foot lifts during a step, as a share of leg length.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _footClearanceShare = 0.35f;

        [Tooltip("Upper limit on step frequency. A safety net: at the single running speed the geometry never reaches it.")]
        [SerializeField, Range(2f, 20f)] private float _maxStepsPerSecond = 12f;

        [Tooltip("How much of the allowed leg reach a normal step actually uses. Below one leaves room for uneven ground.")]
        [SerializeField, Range(0.3f, 1f)] private float _stepReachUseShare = 0.8f;

        [Tooltip("Lower limit on step frequency, so a crawl still reads as walking.")]
        [SerializeField, Range(0.2f, 4f)] private float _minStepsPerSecond = 1.2f;

        [Tooltip("Shortest movement, in meters, that still starts a step instead of a shuffle.")]
        [SerializeField, Min(0.02f)] private float _minStepLength = 0.0948f;

        [Tooltip("How far ahead of the body a foot is planted, as a share of the half step.")]
        [SerializeField, Range(0f, 2f)] private float _stepLeadShare = 1f;

        [Tooltip("How far past the allowed reach a foot must be dragged before it is treated as flight rather than a step.")]
        [SerializeField, Min(1f)] private float _flightThresholdShare = 2f;

        [Tooltip("Share of the step period the foot spends in the air rather than on the ground.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _swingShare = 0.35f;

        [Tooltip("Longest a single foot swing may take, in ticks.")]
        [SerializeField, Range(1, 30)] private int _maxSwingTicks = 6;

        [Tooltip("Shortest a single foot swing may take, in ticks.")]
        [SerializeField, Range(1, 30)] private int _minSwingTicks = 2;

        [Tooltip("Peak height of the arc a swinging foot travels, in meters.")]
        [SerializeField, Min(0f)] private float _swingArcHeight = 0.0948f;

        [Tooltip("How far below the planted height a foot may sink before it looks for new ground, in meters.")]
        [SerializeField, Min(0f)] private float _maxFootGroundDrop = 0.0711f;

        [Tooltip("How far above the planted height a foot may be pushed by rising ground, in meters.")]
        [SerializeField, Min(0f)] private float _maxFootRise = 0.1185f;

        [Tooltip("How quickly a planted foot settles onto new ground height, in seconds. Smaller settles faster.")]
        [SerializeField, Min(0.005f)] private float _groundSettleTimeConstant = 0.04f;

        [Tooltip("How far a planted foot may stay turned away from the body before it is replanted, in degrees.")]
        [SerializeField, Range(5f, 90f)] private float _maxFootYawDrift = 30f;

        [Tooltip("How far ahead of the current turn a foot is aimed, in seconds. Keeps the stance from lagging in a spin.")]
        [SerializeField, Min(0f)] private float _footTurnLeadSeconds = 0.12f;

        [Tooltip("How far a foot is splayed out from the body direction while standing, in degrees.")]
        [SerializeField, Range(0f, 60f)] private float _maxFootYawOffsetDegrees = 25f;

        [Tooltip("How far above the foot the ground search starts, in meters.")]
        [SerializeField, Min(0f)] private float _groundProbeUp = 0.0593f;

        [Tooltip("How far below the foot the ground search reaches before giving up, in meters.")]
        [SerializeField, Min(0.1f)] private float _groundProbeDown = 1.4222f;

        [Tooltip("How far the toe points down while airborne, in degrees.")]
        [SerializeField, Range(0f, 80f)] private float _airToePitchDegrees = 35f;

        [Tooltip("How far the toe points down at the moment the foot leaves the ground, in degrees.")]
        [SerializeField, Range(0f, 80f)] private float _pushOffPitchDegrees = 22f;

        [Tooltip("How quickly the toe angle follows its target, in seconds. Smaller follows faster.")]
        [SerializeField, Min(0.01f)] private float _pitchTimeConstant = 0.08f;

        [Tooltip("How far the feet are pulled up toward the hips while airborne, as a share of leg length.")]
        [SerializeField, Range(0.1f, 1f)] private float _airTuckShare = 0.72f;

        [Tooltip("How quickly a foot chases its target point, in seconds. Smaller chases harder.")]
        [SerializeField, Min(0.01f)] private float _chaseTimeConstant = 0.07f;

        [Tooltip("Distance in meters past which a foot jumps straight to its target instead of chasing it. Covers respawns and teleports.")]
        [SerializeField, Min(0.1f)] private float _teleportThreshold = 1.1852f;

        [Tooltip("How high above the body a pair of legs away from its center looks for ground, in meters. Lets the front legs of a long body step onto a ledge.")]
        [SerializeField, Min(0f)] private float _girdleProbeUp = 1.1f;

        [Tooltip("How quickly a pair of legs away from the body center follows a change of ground height, in seconds.")]
        [SerializeField, Min(0f)] private float _girdleHeightTimeConstant = 0.05f;

        [Tooltip("Change of ground height under a pair of legs, in meters, above which that pair hops instead of stepping.")]
        [SerializeField, Min(0.01f)] private float _girdleHopHeight = 0.3f;

        [Tooltip("How quickly a tucked foot follows its target while its pair of legs hops onto a ledge, in seconds. Smaller lands sooner.")]
        [SerializeField, Min(0.005f)] private float _hopChaseTimeConstant = 0.035f;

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

        /// <summary>
        /// Насколько выше тела пояс, вынесенный от корня, ищет свою опору.
        /// </summary>
        /// <remarks>
        /// Двуногого не касается: у него пояс стоит прямо над корнем, и опору ему даёт
        /// симуляция. А у четвероногого передний пояс оказывается над уступом раньше
        /// корня, и без своего щупа передние ноги не могут на уступ встать: сустав
        /// остаётся внизу, а стопа выше сустава запрещена.
        /// </remarks>
        public float GirdleProbeUp => _girdleProbeUp;

        /// <summary>Время сглаживания, за которое высота пояса догоняет опору под ним.</summary>
        public float GirdleHeightTimeConstant => _girdleHeightTimeConstant;

        /// <summary>
        /// Перепад опоры под поясом, с которого пояс не шагает, а перепрыгивает.
        /// </summary>
        /// <remarks>
        /// Ступенька в блок — метр, а нога зверя — полметра: перешагнуть её нельзя, можно
        /// только запрыгнуть, как запрыгивает на неё и игрок. Порог меньше блока с запасом:
        /// всё, что в воксельном мире выше пары сантиметров, — это уже целый блок.
        /// </remarks>
        public float GirdleHopHeight => _girdleHopHeight;

        /// <summary>
        /// Как быстро поджатая стопа прыгающего пояса догоняет свою цель.
        /// </summary>
        /// <remarks>
        /// Быстрее, чем стопа в обычном прыжке: пояс не садится, пока стопы не поднялись над
        /// ступенью, и на лестнице на скорости медленный догон держал все лапы в воздухе
        /// большую часть пути.
        /// </remarks>
        public float HopChaseTimeConstant => _hopChaseTimeConstant;
    }
}

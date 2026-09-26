using System;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>
    /// Постановка стоп одного существа: где они стоят, какие идут в переносе
    /// и что делать, когда опоры под ними нет.
    /// </summary>
    /// <remarks>
    /// Состояние шагателя живёт здесь, а не в компонентах Entitas, и это сознательно
    /// (обоснование — в <c>decisions.md</c>): по сети оно не едет, при откате предсказания
    /// не переигрывается и вообще ничего не решает в игре. Класс при этом не знает ни про
    /// Unity-объекты, ни про кости — только точки в мире, — поэтому проверяется тестами
    /// без сцены.
    ///
    /// <b>Главное правило: опорная стопа не двигается и не сглаживается.</b> Пока нога
    /// опорная, её точка не пересчитывается и не подтягивается — она просто лежит в поле.
    /// Проскальзывание становится невозможным по построению.
    ///
    /// <b>Второе правило, и оно сильнее первого: стопа всегда ниже таза и всегда в пределах
    /// длины ноги.</b> Держится безусловно, последним действием, в любом режиме — см.
    /// <see cref="Constrain"/>. Это то самое ограничение достижимого множества, ради которого
    /// обычно заводят решатель IK; считается оно шаром вокруг сустава и стоит десяток строк.
    /// Когда тело едет быстрее, чем ноги успевают переставляться, именно оно и подтягивает
    /// отставшую стопу — то есть опорная стопа начинает скользить. Это сознательный размен:
    /// проскальзывание читается лучше, чем нога, растянутая на метр за спину.
    ///
    /// <b>Три режима на стопу.</b> Опорная стоит намертво. В переносе идёт по дуге за
    /// отведённое время и в конце встаёт точно в цель. В режиме догона (воздух, приземление)
    /// сглаженно тянется к желаемой точке.
    ///
    /// <b>Одна общая фаза назначает отрывы всех ног.</b> Расстояние от дома и угол корпуса
    /// не запускают каждую стопу независимо: они только говорят, что назначенной общей
    /// фазой ноге пора шагнуть. После отрыва очередь переходит следующей по циклу ноге
    /// и открывается не раньше, чем фаза дойдёт до её смещения. Поэтому одно событие —
    /// приземление или поворот — не может сорвать все стопы с земли одним кадром.
    ///
    /// <b>Ног сколько угодно, но разложены они парами.</b> Все правила, которые смотрят на
    /// соседку, — «не заступать за неё», приставной шаг, разведение стоп, — смотрят на
    /// соседку по поясу (<see cref="LegPairLayout"/>). Очередь отрывов при этом общая на все
    /// ноги и задаётся фазами походки (<see cref="GaitSet"/>). Двуногий — это один пояс
    /// и фазы 0 и 0.5, то есть в точности прежний шагатель на пару стоп: правила пары
    /// в нём не менялись, их стало можно повторить несколько раз вдоль корпуса.
    /// </remarks>
    public sealed class FootPlacement
    {
        /// <summary>Сколько «отдыха» приписывается стопам при первой постановке.</summary>
        /// <remarks>
        /// Любое число больше шагового периода: смысл в том, чтобы ограничение частоты
        /// не задержало первый шаг после появления, телепорта или коррекции предсказания.
        /// </remarks>
        private const float INITIAL_REST_SECONDS = 10f;

        /// <summary>Номер левой ноги первой пары. Так нумеруются все пары: левая чётная, правая нечётная.</summary>
        private const int LEFT = 0;

        /// <summary>Номер правой ноги первой пары.</summary>
        private const int RIGHT = 1;

        private const int LEGS_PER_PAIR = 2;

        /// <summary>Номер «ни одной ноги»: очередь только что начата, и прошлого отрыва нет.</summary>
        private const int NO_LEG = -1;

        /// <summary>Фазы двуногого без набора походок: левая в начале цикла, правая в середине.</summary>
        private static readonly float[] BipedPhases = { 0f, 0.5f };

        /// <summary>Походки вида. Пусто у двуногого, которому хватает одной, заданной настройками ног.</summary>
        private readonly GaitSet _gaits;

        private readonly Foot[] _feet;
        private readonly float3[] _homes;
        private readonly float3[] _hips;
        private readonly float3[] _pairRoots;
        private readonly LegPairLayout[] _singlePair = new LegPairLayout[1];

        private float3 _previousRoot;
        private float _previousBodyYaw;
        private float _gaitPhase;
        private float _stepPhaseProgress;
        private float3 _bodyVelocity;
        private quaternion _rotation = quaternion.identity;
        private int _nextLeg;
        private int _lastLeg = NO_LEG;
        private float _lastLiftPhase;
        private int _gaitIndex;
        private int _timingPair;
        private bool _isInitialized;
        private bool _hasStepSequence;
        private bool _isStoppingRecovery;
        private bool _wasAirborne;
        private float _stoppingSwingSeconds;

        /// <summary>Двуногий: одна пара ног и одна походка с долей переноса из настроек ног.</summary>
        public FootPlacement()
            : this(null, 1)
        {
        }

        /// <summary>
        /// Существо с набором походок. Число ног берётся из фаз походок и обязано быть чётным.
        /// </summary>
        public FootPlacement(GaitSet gaits)
            : this(gaits, PairCountOf(gaits))
        {
        }

        private FootPlacement(GaitSet gaits, int pairCount)
        {
            _gaits = gaits;
            _feet = new Foot[pairCount * LEGS_PER_PAIR];
            _homes = new float3[pairCount * LEGS_PER_PAIR];
            _hips = new float3[pairCount];
            _pairRoots = new float3[pairCount];
        }

        /// <summary>Сколько всего ног.</summary>
        public int LegCount => _feet.Length;

        /// <summary>Сколько поясов — пар «левая, правая».</summary>
        public int PairCount => _hips.Length;

        /// <summary>Какая походка из набора сейчас идёт. У двуногого без набора всегда ноль.</summary>
        public int GaitIndex => _gaitIndex;

        /// <summary>Точка щиколотки левой стопы первой пары, которую надо нарисовать в этом кадре.</summary>
        public float3 LeftFoot => FootOf(LEFT);

        /// <summary>Точка щиколотки правой стопы первой пары.</summary>
        public float3 RightFoot => FootOf(RIGHT);

        /// <summary>Курс левой стопы первой пары в радианах.</summary>
        public float LeftYaw => FootYawOf(LEFT);

        /// <summary>Курс правой стопы первой пары в радианах.</summary>
        public float RightYaw => FootYawOf(RIGHT);

        /// <summary>Угол носка левой стопы первой пары вниз, в радианах.</summary>
        public float LeftPitch => FootPitchOf(LEFT);

        /// <summary>Угол носка правой стопы первой пары вниз, в радианах.</summary>
        public float RightPitch => FootPitchOf(RIGHT);

        /// <summary>
        /// Фаза походки: в момент отрыва ноги она равна фазе этой ноги в походке.
        /// У двуногого это ноль на отрыве левой стопы и половина — на отрыве правой.
        /// </summary>
        /// <remarks>
        /// Нужна вторичному движению: мах кистями идёт в противофазе ногам, покачивание
        /// и крен корпуса — от той же фазы. Между шагами она едет сама по текущему шаговому
        /// периоду, а на каждом отрыве защёлкивается — так она остаётся привязанной
        /// к настоящим шагам, а не живёт своей жизнью.
        /// </remarks>
        public float GaitPhase => _gaitPhase;

        /// <summary>Скорость видимого тела, посчитанная по смещению корня за кадр.</summary>
        /// <remarks>
        /// Берётся отсюда, а не из компонентов сущности, ровно по той же причине, по которой
        /// шагатель считает от сглаженного объекта: вторичное движение обязано отвечать тому,
        /// что видно на экране, а не тому, что посчитала симуляция.
        /// </remarks>
        public float3 BodyVelocity => _bodyVelocity;

        /// <summary>Летит ли существо. Приходит флагом из симуляции, а не выводится щупом.</summary>
        public bool IsAirborne => _wasAirborne;

        /// <summary>Идёт ли перенос хотя бы одной стопы.</summary>
        public bool IsStepping => CountStepping() > 0;

        /// <summary>Стоит ли левая стопа первой пары на земле, то есть не двигается вовсе.</summary>
        public bool IsLeftPlanted => IsPlanted(LEFT);

        /// <summary>Стоит ли правая стопа первой пары на земле.</summary>
        public bool IsRightPlanted => IsPlanted(RIGHT);

        /// <summary>Дом левой стопы первой пары.</summary>
        public float3 LeftHome => FootHomeOf(LEFT);

        /// <summary>Дом правой стопы первой пары.</summary>
        public float3 RightHome => FootHomeOf(RIGHT);

        /// <summary>Точка тазового сустава первой пары: от неё считаются ограничения её ног.</summary>
        public float3 Hip => HipOf(0);

        /// <summary>Точка щиколотки стопы, которую надо нарисовать в этом кадре.</summary>
        public float3 FootOf(int leg)
        {
            return _feet[leg].Rendered;
        }

        /// <summary>Курс стопы в радианах.</summary>
        public float FootYawOf(int leg)
        {
            return _feet[leg].RenderedYaw;
        }

        /// <summary>Угол носка стопы вниз, в радианах.</summary>
        public float FootPitchOf(int leg)
        {
            return _feet[leg].Pitch;
        }

        /// <summary>Стоит ли стопа на земле, то есть не двигается вовсе.</summary>
        public bool IsPlanted(int leg)
        {
            return _feet[leg].Mode == FootMode.Planted;
        }

        /// <summary>Дом стопы: точка, к которой её тянет тело.</summary>
        /// <remarks>
        /// Наружу отдаётся ради гизмо: отход стопы от дома — главное число шагателя,
        /// и увидеть его глазами дешевле, чем вычитать из лога.
        /// </remarks>
        public float3 FootHomeOf(int leg)
        {
            return _homes[leg];
        }

        /// <summary>Точка сустава пояса в мире — таз или плечи. От неё считаются ограничения ног пары.</summary>
        public float3 HipOf(int pair)
        {
            return _hips[pair];
        }

        /// <summary>
        /// Считает один кадр постановки двуногого. Корень — ступни персонажа, поворот — курс корпуса.
        /// </summary>
        /// <param name="isGrounded">
        /// Флаг опоры <b>из симуляции</b>. Раньше шагатель выводил его сам щупом на 1.2 м вниз —
        /// и объявлял приземление за метр с лишним до касания: присед успевал распрямиться
        /// до того, как персонаж коснётся земли, и удара не было видно вовсе.
        /// </param>
        public void Update(
            float3 root,
            quaternion rotation,
            in CharacterProportions body,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            _singlePair[0] = new LegPairLayout(0f, body);

            Update(root, rotation, _singlePair, isGrounded, deltaTime, world, settings);
        }

        /// <summary>
        /// Считает один кадр постановки существа с любым числом поясов.
        /// </summary>
        /// <param name="pairs">Пояса от переднего к заднему; их число обязано совпадать с <see cref="PairCount"/>.</param>
        public void Update(
            float3 root,
            quaternion rotation,
            LegPairLayout[] pairs,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (pairs.Length != PairCount)
                throw new ArgumentException("Шагатель собран на " + PairCount + " пар ног, а пришло " + pairs.Length + ".", nameof(pairs));

            float3 shift = root - _previousRoot;
            float bodyYaw = YawOf(rotation);
            bool isTeleport = math.length(shift) > settings.Legs.TeleportThreshold;

            _rotation = rotation;
            _timingPair = TimingPairOf(pairs);

            for (int pair = 0; pair < PairCount; pair++)
            {
                _pairRoots[pair] = PairRootOf(root, rotation, pairs[pair].ForwardOffset);
                _hips[pair] = _pairRoots[pair] + new float3(0f, pairs[pair].Body.HipHeight, 0f);
            }

            for (int leg = 0; leg < LegCount; leg++)
            {
                CharacterProportions body = pairs[PairOf(leg)].Body;
                float3 home = HomePointOf(_pairRoots[PairOf(leg)], rotation, SideSignOf(leg) * body.StanceHalfWidth, body, isGrounded, world, settings);

                _homes[leg] = Constrain(leg, home, body);
            }

            if (_isInitialized == false || isTeleport)
            {
                _isInitialized = true;
                _wasAirborne = false;
                _gaitIndex = 0;

                for (int leg = 0; leg < LegCount; leg++)
                {
                    Plant(ref _feet[leg], _homes[leg], bodyYaw);

                    // Первый шаг ограничением частоты не задерживается. Задержанный, он копит
                    // отход от дома вдвое больше обычного — и обе ноги уходят в перенос разом,
                    // потому что отставшей это разрешено. Снаружи это выглядит как подскок
                    // на старте движения.
                    _feet[leg].SinceStep = INITIAL_REST_SECONDS;
                    _feet[leg].Pitch = 0f;
                }

                _isStoppingRecovery = false;

                ResetStepSequence();

                Remember(root, bodyYaw);

                return;
            }

            float3 previousVelocity = _bodyVelocity;
            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;

            _bodyVelocity = velocity;

            float turnRate = deltaTime > 0f ? FootStepper.WrappedAngle(bodyYaw - _previousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float previousBodySpeed = math.length(new float3(previousVelocity.x, 0f, previousVelocity.z));
            float stoppingSpeed = settings.Legs.MinStepLength * settings.Legs.MinStepsPerSecond;
            bool isMoving = bodySpeed > stoppingSpeed;
            bool wasMoving = previousBodySpeed > stoppingSpeed;
            bool justStopped = isGrounded && _wasAirborne == false
                && isMoving == false
                && wasMoving;

            SelectGait(bodySpeed);

            float swingShare = SwingShareOf(settings);
            CharacterProportions timingBody = pairs[_timingPair].Body;
            float gaitPeriod = FootStepper.GaitPeriodOf(bodySpeed, turnRate, timingBody, swingShare, settings);
            float swingSeconds = FootStepper.SwingSecondsForPeriod(gaitPeriod, swingShare, settings);

            for (int leg = 0; leg < LegCount; leg++)
                _feet[leg].SinceStep += deltaTime;

            if (isGrounded == false)
            {
                _wasAirborne = true;
                _isStoppingRecovery = false;

                for (int leg = 0; leg < LegCount; leg++)
                {
                    CharacterProportions body = pairs[PairOf(leg)].Body;
                    float3 airTarget = AirTargetOf(_hips[PairOf(leg)], rotation, SideSignOf(leg) * body.StanceHalfWidth, body, settings);

                    Chase(ref _feet[leg], airTarget, bodyYaw, deltaTime, settings);
                }

                for (int leg = 0; leg < LegCount; leg++)
                    ApplyPitch(ref _feet[leg], deltaTime, settings);

                ApplyConstraints(pairs);

                return;
            }

            // Приземление: стопы доезжают до земли переносом, а не догоном, и режим воздуха
            // снимается сразу. Раньше он снимался по близости стопы к дому — а на бегу дом
            // убегает быстрее, чем догон его закрывает, и шагатель оставался в догоне
            // навсегда. Снаружи это выглядело так: после прыжка ноги перестают шагать.
            if (_wasAirborne)
            {
                _wasAirborne = false;
                _isStoppingRecovery = false;

                for (int leg = 0; leg < LegCount; leg++)
                    StartLanding(ref _feet[leg], _homes[leg], bodyYaw, swingSeconds);

                // После общего касания новый цикл начинает нога по направлению движения.
                // Дальше ноги чередуются общей фазой, поэтому одинаковое состояние
                // приземлившихся стоп больше не может сорвать их с земли одним кадром.
                BeginStepSequence(LeadingLegOf(velocity, rotation));
            }

            // Цель приземления обновляется каждый кадр. Захваченная один раз в момент
            // касания, она берётся от сглаженного графического объекта, который в этот кадр
            // ещё не осел, — и стопа встаёт на пару сантиметров выше земли и остаётся так
            // стоять, потому что опорная нога не пересчитывается.
            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_feet[leg].IsLanding)
                    _feet[leg].SwingTo = _homes[leg];
            }

            if (isMoving)
                _isStoppingRecovery = false;

            bool ownsStoppingRecovery = isMoving == false
                && UpdateStoppingRecovery(justStopped, previousBodySpeed, bodyYaw, timingBody, swingShare, settings);

            if (ownsStoppingRecovery == false)
            {
                for (int leg = 0; leg < LegCount; leg++)
                    UpdateStepTargetConstraints(leg, rotation, velocity, deltaTime, pairs[PairOf(leg)].Body, swingShare, settings);
            }

            for (int leg = 0; leg < LegCount; leg++)
                Advance(ref _feet[leg], deltaTime);

            AdvanceGaitPhase(gaitPeriod, deltaTime);

            if (ownsStoppingRecovery == false)
                TryStartScheduledSteps(rotation, velocity, bodyYaw, turnRate, gaitPeriod, deltaTime, pairs, swingSeconds, swingShare, world, settings);

            for (int leg = 0; leg < LegCount; leg++)
                Render(ref _feet[leg]);

            for (int leg = 0; leg < LegCount; leg++)
                ApplyPitch(ref _feet[leg], deltaTime, settings);

            for (int leg = 0; leg < LegCount; leg++)
                SettleOnGround(ref _feet[leg], _pairRoots[PairOf(leg)], isGrounded, deltaTime, pairs[PairOf(leg)].Body, world, settings);

            ApplyConstraints(pairs);
        }

        /// <summary>Сколько поясов описывает набор походок: половина числа фаз.</summary>
        /// <remarks>
        /// Все походки набора обязаны знать одно и то же число ног, и оно обязано быть
        /// чётным: шагатель раскладывает ноги парами. Ошибка авторинга ловится здесь,
        /// при создании, а не ногой, повисшей в воздухе без пары.
        /// </remarks>
        private static int PairCountOf(GaitSet gaits)
        {
            if (gaits == null || gaits.Count == 0)
                throw new ArgumentException("У набора походок нет ни одной походки.", nameof(gaits));

            int legCount = gaits[0].Phases.Count;

            if (legCount == 0 || legCount % LEGS_PER_PAIR != 0)
                throw new ArgumentException("Ног в походке «" + gaits[0].Name + "» " + legCount + ", а шагатель раскладывает их парами.", nameof(gaits));

            for (int index = 1; index < gaits.Count; index++)
            {
                if (gaits[index].Phases.Count != legCount)
                    throw new ArgumentException("Походки «" + gaits[0].Name + "» и «" + gaits[index].Name + "» знают разное число ног.", nameof(gaits));
            }

            return legCount / LEGS_PER_PAIR;
        }

        private static int PairOf(int leg)
        {
            return leg / LEGS_PER_PAIR;
        }

        /// <summary>Соседка по поясу: у левой — правая, у правой — левая.</summary>
        private static int PartnerOf(int leg)
        {
            return leg % LEGS_PER_PAIR == LEFT ? leg + 1 : leg - 1;
        }

        /// <summary>Сторона ноги как знак: минус у левой, плюс у правой.</summary>
        private static float SideSignOf(int leg)
        {
            return leg % LEGS_PER_PAIR == LEFT ? -1f : 1f;
        }

        /// <summary>Точка под поясом: корень, сдвинутый вдоль курса корпуса.</summary>
        /// <remarks>
        /// Нулевое смещение возвращает корень без единой операции. Двуногий обязан шагать
        /// побитово так же, как до обобщения шагателя, а поворот нулевого вектора даёт
        /// минус ноль и тащит его дальше в сумму.
        /// </remarks>
        private static float3 PairRootOf(float3 root, quaternion rotation, float forwardOffset)
        {
            if (forwardOffset == 0f)
                return root;

            return root + math.mul(rotation, new float3(0f, 0f, forwardOffset));
        }

        /// <summary>
        /// Пояс, который задаёт темп: тот, у которого ноги короче всего.
        /// </summary>
        /// <remarks>
        /// Период у всех ног общий — иначе нет общей фазы, на которой держится очередь
        /// отрывов. А период выводится из вылета ноги: длинной ноге хватает и медленного
        /// темпа, короткой нет. Поэтому темп выбирает короткая, и длинная просто шагает
        /// короче своего предела.
        /// </remarks>
        private static int TimingPairOf(LegPairLayout[] pairs)
        {
            int shortest = 0;

            for (int pair = 1; pair < pairs.Length; pair++)
            {
                if (pairs[pair].Body.LegReach < pairs[shortest].Body.LegReach)
                    shortest = pair;
            }

            return shortest;
        }

        /// <summary>Фаза ноги в идущей походке.</summary>
        private float PhaseOf(int leg)
        {
            return _gaits == null ? BipedPhases[leg] : _gaits[_gaitIndex].Phases[leg];
        }

        /// <summary>Доля переноса идущей походки. У двуногого без набора — из настроек ног.</summary>
        private float SwingShareOf(CharacterAnimationSettings settings)
        {
            return _gaits == null ? settings.Legs.SwingShare : _gaits[_gaitIndex].SwingShare;
        }

        /// <summary>Сколько ног разом может висеть в воздухе. У двуногого без набора — без потолка.</summary>
        private int MaxLegsInAir()
        {
            return _gaits == null ? LegCount : _gaits[_gaitIndex].MaxLegsInAir;
        }

        private int CountStepping()
        {
            int count = 0;

            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_feet[leg].Mode == FootMode.Stepping)
                    count++;
            }

            return count;
        }

        /// <summary>
        /// Выбирает походку по скорости и переводит очередь отрывов на её фазы.
        /// </summary>
        /// <remarks>
        /// Очередь продолжается с той ноги, чья фаза в новой походке идёт следующей после
        /// текущей фазы, — цикл при смене походки не начинается заново. Прошлый отрыв при
        /// этом забывается: его фаза принадлежала старой походке, и мерить от неё интервал
        /// до следующей ноги значит мерить чужой линейкой.
        /// </remarks>
        private void SelectGait(float bodySpeed)
        {
            if (_gaits == null)
                return;

            int selected = _gaits.Select(_gaitIndex, bodySpeed);

            if (selected == _gaitIndex)
                return;

            _gaitIndex = selected;
            _nextLeg = LegAfterPhase(_gaitPhase);
            _lastLeg = NO_LEG;
        }

        /// <summary>
        /// Подтягивает опорную стопу по высоте к найденной опоре.
        /// </summary>
        /// <remarks>
        /// Правится <b>только высота отрисовки</b> — точка, в которой стопа считается стоящей,
        /// не двигается, поэтому проскальзывания это не возвращает.
        ///
        /// Нужно затем, что точка постановки берётся от сглаженного графического объекта,
        /// а он в момент касания ещё не осел на землю. Стопа вставала на пару сантиметров
        /// выше и оставалась так стоять до следующего шага: опорная нога не пересчитывается
        /// по построению.
        /// </remarks>
        private static void SettleOnGround(
            ref Foot foot,
            float3 root,
            bool isGrounded,
            float deltaTime,
            in CharacterProportions body,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (foot.Mode != FootMode.Planted)
                return;

            float ground = FootStepper.SupportedGroundOf(world, root, foot.Position, isGrounded, settings) + body.AnkleHeight;
            float3 settled = foot.Rendered;

            settled.y = FootStepper.SmoothedScalar(settled.y, ground, deltaTime, settings.Legs.GroundSettleTimeConstant);
            foot.Rendered = settled;
        }

        /// <summary>Курс, на который смотрит поворот: угол вокруг Y в радианах.</summary>
        private static float YawOf(quaternion rotation)
        {
            float3 forward = math.mul(rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        /// <summary>
        /// Дом стопы: точка под поясом, отведённая в сторону на полуширину стойки
        /// и посаженная на найденную опору.
        /// </summary>
        private static float3 HomePointOf(
            float3 root,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            bool isGrounded,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            float3 home = root + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            home.y = FootStepper.SupportedGroundOf(world, root, home, isGrounded, settings) + body.AnkleHeight;

            return home;
        }

        /// <summary>
        /// Желаемая точка стопы в воздухе: под тазом, поджатая на долю длины ноги.
        /// </summary>
        /// <remarks>
        /// Считается <b>от таза</b>, а не от дома. От дома она считалась раньше — а дом
        /// в полёте вырождается в точку на уровне самих ступней, и стопа с поджатием сверху
        /// оказывалась выше таза. Ровно это и видно было на приёмке: в падении ноги
        /// задирались выше тела.
        /// </remarks>
        private static float3 AirTargetOf(
            float3 hip,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            CharacterAnimationSettings settings)
        {
            float3 target = hip + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            // Поджатие считается от РАБОЧЕЙ длины ноги в покое, а не от предельного вылета.
            // От предельного оно уводило стопу ниже собственных ступней, стоило разрешить
            // ноге тянуться подальше: доля-то одна, а вылет вырос.
            target.y = hip.y - body.LegDrop * settings.Legs.AirTuckShare;

            return target;
        }

        /// <summary>
        /// Загоняет точку в достижимое от сустава пояса множество: ниже сустава на зазор
        /// и не дальше длины ноги.
        /// </summary>
        private float3 Constrain(int leg, float3 point, in CharacterProportions body)
        {
            return FootStepper.ConstrainedToJoint(
                point,
                _hips[PairOf(leg)],
                _rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth);
        }

        /// <summary>
        /// Накладывает ограничения ноги на то, что будет нарисовано в этом кадре.
        /// </summary>
        /// <remarks>
        /// Правится <b>только точка отрисовки</b>, а не та, в которой стопа считается стоящей.
        /// Иначе подтягивание накапливалось бы: стопа сползала бы к телу на каждом кадре,
        /// и опорная нога поехала бы даже там, где тело стоит.
        /// </remarks>
        private void ApplyConstraints(LegPairLayout[] pairs)
        {
            for (int leg = 0; leg < LegCount; leg++)
                _feet[leg].Rendered = Constrain(leg, _feet[leg].Rendered, pairs[PairOf(leg)].Body);

            for (int pair = 0; pair < PairCount; pair++)
                SeparateFeet(pair, pairs[pair].Body);
        }

        /// <summary>
        /// Разводит стопы пары, если они всё-таки сошлись ближе допустимого.
        /// </summary>
        /// <remarks>
        /// Страховка последней инстанции, и нужна она там, где геометрия честно не сходится:
        /// на ходьбе боком короткие ноги не достают туда, куда уезжает тело, обе стопы
        /// упираются в свои пределы с одной стороны — и ограничение вылета ставит их
        /// в одну и ту же точку. Разойтись им после этого нечем: цель шага соседку учитывает,
        /// а подтягивание к тазу — нет.
        ///
        /// Правило «стопы не сливаются в точку» держится безусловно, поэтому здесь оно
        /// и дожимается. Двигается только отрисовка; точки постановки не трогаются, так что
        /// шаг после этого считается от честных мест. При боковом и диагональном движении
        /// порядок по локальной X не навязывается: там стопы разводятся поперёк траектории,
        /// а обязательными остаются только настоящая дистанция между ними и длина ноги.
        /// </remarks>
        private void SeparateFeet(int pair, in CharacterProportions body)
        {
            ref Foot left = ref _feet[pair * LEGS_PER_PAIR + LEFT];
            ref Foot right = ref _feet[pair * LEGS_PER_PAIR + RIGHT];
            float3 hip = _hips[pair];

            quaternion inverse = math.inverse(_rotation);
            float3 localLeft = math.mul(inverse, left.Rendered - hip);
            float3 localRight = math.mul(inverse, right.Rendered - hip);
            bool hasLateralMovement = FootStepper.IsSidewaysMovement(_bodyVelocity, _rotation)
                || FootStepper.IsDiagonalMovement(_bodyVelocity, _rotation);

            // Опорную стопу разведение не двигает: она стоит на земле, и любой её сдвиг —
            // это проскальзывание, то самое, на которое жаловался пользователь. Всю поправку
            // забирает переносимая стопа. Когда обе в одном состоянии, делим пополам, как
            // и раньше.
            float leftShare = ShareOfSeparation(left, right);
            float rightShare = 1f - leftShare;

            if (hasLateralMovement == false && localLeft.x >= localRight.x)
            {
                // Порядок важнее расстояния: при быстром довороте соседняя стопа сама
                // продолжает перенос и может пересечь уже исправленную цель между кадрами.
                // Разводим в ТЕКУЩИХ осях корпуса, а не вдоль мировой линии между ними —
                // иначе продольный разнос маскирует заступ.
                float center = localLeft.x * rightShare + localRight.x * leftShare;

                localLeft.x = center - body.MinFootSeparation * rightShare;
                localRight.x = center + body.MinFootSeparation * leftShare;

                left.Rendered = hip + math.mul(_rotation, localLeft);
                right.Rendered = hip + math.mul(_rotation, localRight);
            }

            float3 offset = right.Rendered - left.Rendered;
            float3 flat = new float3(offset.x, 0f, offset.z);
            float distance = math.length(flat);

            if (distance >= body.MinFootSeparation)
                return;

            float3 axis = distance > math.EPSILON
                ? flat / distance
                : math.mul(_rotation, hasLateralMovement ? math.forward() : math.right());

            float push = body.MinFootSeparation - distance;

            left.Rendered -= axis * (push * leftShare);
            right.Rendered += axis * (push * rightShare);
        }

        /// <summary>Какую долю разведения берёт на себя левая стопа.</summary>
        /// <remarks>
        /// Ноль означает «левая стоит на земле и не двигается вовсе», единица — обратное.
        /// Половина остаётся там, где обе стопы в одном состоянии: обе в переносе или обе
        /// стоят. Второй случай — редкость, и делить его пополам честнее, чем выбирать
        /// сторону по номеру.
        /// </remarks>
        private static float ShareOfSeparation(in Foot left, in Foot right)
        {
            bool isLeftPlanted = left.Mode == FootMode.Planted;
            bool isRightPlanted = right.Mode == FootMode.Planted;

            if (isLeftPlanted == isRightPlanted)
                return 0.5f;

            return isLeftPlanted ? 0f : 1f;
        }

        private static void Plant(ref Foot foot, float3 point, float yaw)
        {
            foot.Position = point;
            foot.Rendered = point;
            foot.Yaw = yaw;
            foot.RenderedYaw = yaw;
            foot.Mode = FootMode.Planted;
            foot.IsLanding = false;
            foot.SinceStep = 0f;
        }

        /// <summary>
        /// Заводит перенос стопы на землю после полёта.
        /// </summary>
        /// <remarks>
        /// Переносом, а не догоном: перенос кончается точной постановкой, и после него машина
        /// возвращается к обычному шагу. Дуги у этого переноса нет — стопа идёт вниз, и подъём
        /// по дороге читался бы как лишний подскок.
        /// </remarks>
        private static void StartLanding(ref Foot foot, float3 home, float bodyYaw, float swingSeconds)
        {
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = 0f;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;
            foot.IsLanding = true;
        }

        /// <summary>
        /// Последовательно возвращает стопы под остановившееся тело, всегда сохраняя
        /// опору у каждой пары.
        /// </summary>
        /// <remarks>
        /// Обычная фаза на нулевой скорости намеренно медленная и могла почти полсекунды
        /// держать стопы в беговой позе. Остановка — отдельное событие: стопа, которая
        /// была в переносе, сразу разворачивается домой, а соседка по поясу остаётся на
        /// земле; после постановки возвращается самая далёкая от дома стопа, по одной за раз.
        /// </remarks>
        private bool UpdateStoppingRecovery(
            bool justStopped,
            float previousBodySpeed,
            float bodyYaw,
            in CharacterProportions timingBody,
            float swingShare,
            CharacterAnimationSettings settings)
        {
            if (justStopped)
            {
                _isStoppingRecovery = true;
                _stoppingSwingSeconds = FootStepper.SwingSecondsOf(previousBodySpeed, timingBody, swingShare, settings);
                ResetStepSequence();

                for (int leg = 0; leg < LegCount; leg++)
                {
                    if (_feet[leg].Mode == FootMode.Stepping && _feet[PartnerOf(leg)].Mode == FootMode.Planted)
                        StartReturnStep(ref _feet[leg], _homes[leg], bodyYaw, _stoppingSwingSeconds, settings);
                }
            }

            if (_isStoppingRecovery == false)
                return false;

            if (CountStepping() > 0)
                return true;

            int farthest = 0;
            float farthestDrift = math.distance(_feet[0].Position, _homes[0]);

            for (int leg = 1; leg < LegCount; leg++)
            {
                float drift = math.distance(_feet[leg].Position, _homes[leg]);

                if (drift > farthestDrift)
                {
                    farthest = leg;
                    farthestDrift = drift;
                }
            }

            if (farthestDrift <= 0.01f)
            {
                _isStoppingRecovery = false;
                ResetStepSequence();

                return false;
            }

            StartReturnStep(ref _feet[farthest], _homes[farthest], bodyYaw, _stoppingSwingSeconds, settings);

            return true;
        }

        /// <summary>Начинает короткий обычный перенос прямо в дом стопы.</summary>
        private static void StartReturnStep(
            ref Foot foot,
            float3 home,
            float bodyYaw,
            float swingSeconds,
            CharacterAnimationSettings settings)
        {
            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
            foot.SwingTo = home;
            foot.SwingToYaw = bodyYaw;
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;
            foot.IsLanding = false;
        }

        /// <summary>
        /// Запускает стопы, назначенные общей фазой походки, — по одной, пока очередь
        /// пропускает.
        /// </summary>
        /// <remarks>
        /// Ноги с одинаковой фазой — диагональная пара рыси — обязаны оторваться в одном
        /// кадре, поэтому очередь опрашивается, пока она открыта. У двуногого за отрывом
        /// всегда следует полупериод ожидания, и второй запуск в том же кадре не случается.
        /// </remarks>
        private void TryStartScheduledSteps(
            quaternion rotation,
            float3 velocity,
            float bodyYaw,
            float turnRate,
            float gaitPeriod,
            float deltaTime,
            LegPairLayout[] pairs,
            float swingSeconds,
            float swingShare,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (_hasStepSequence == false)
                BeginStepSequence(LeadingLegOf(velocity, rotation));

            for (int attempt = 0; attempt < LegCount; attempt++)
            {
                bool didStart = TryStartScheduledStep(
                    rotation,
                    velocity,
                    bodyYaw,
                    turnRate,
                    gaitPeriod,
                    deltaTime,
                    pairs,
                    swingSeconds,
                    swingShare,
                    world,
                    settings);

                if (didStart == false)
                    return;
            }
        }

        /// <summary>
        /// Пытается запустить ровно одну стопу, назначенную общей фазой походки.
        /// </summary>
        /// <remarks>
        /// Раньше стопы опрашивались независимо. Одинаковое событие — приземление или
        /// резкий доворот корпуса — удовлетворяло всем триггерам в одном кадре, и ноги
        /// отрывались вместе. Теперь расстояние и угол только говорят, что назначенной ноге
        /// пора шагнуть; очередь и минимальный интервал принадлежат одной общей фазе.
        /// </remarks>
        private bool TryStartScheduledStep(
            quaternion rotation,
            float3 velocity,
            float bodyYaw,
            float turnRate,
            float gaitPeriod,
            float deltaTime,
            LegPairLayout[] pairs,
            float swingSeconds,
            float swingShare,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            int partner = PartnerOf(_nextLeg);
            CharacterProportions nextBody = pairs[PairOf(_nextLeg)].Body;
            bool nextMustRecoverReach = _feet[_nextLeg].Mode != FootMode.Stepping && IsOutOfReach(_nextLeg, nextBody);
            bool partnerMustRecoverReach = _feet[partner].Mode != FootMode.Stepping && IsOutOfReach(partner, nextBody);

            if (FootStepper.IsDiagonalMovement(velocity, rotation) && nextMustRecoverReach == false && partnerMustRecoverReach)
                _nextLeg = partner;

            float phaseGate = math.max(GapToNextLift() - deltaTime / math.max(gaitPeriod, math.EPSILON), 0f);

            if (_stepPhaseProgress + 0.0001f < phaseGate)
                return false;

            int leg = _nextLeg;
            int pair = PairOf(leg);

            if (CountStepping() >= MaxLegsInAir())
                return false;

            bool didStart = TryStartStep(
                ref _feet[leg],
                _feet[PartnerOf(leg)],
                _homes[leg],
                SideSignOf(leg),
                _pairRoots[pair],
                rotation,
                velocity,
                bodyYaw,
                turnRate,
                _hips[pair],
                pairs[pair].Body,
                swingSeconds,
                swingShare,
                world,
                settings);

            if (didStart == false)
                return false;

            _gaitPhase = PhaseOf(leg);
            _stepPhaseProgress = 0f;
            _lastLeg = leg;
            _lastLiftPhase = PhaseOf(leg);
            _nextLeg = NextInCycle(leg);

            return true;
        }

        /// <summary>
        /// Какую долю периода фаза обязана пройти от прошлого отрыва до следующего.
        /// </summary>
        /// <remarks>
        /// Разница фаз двух ног по циклу. Ноги с одной фазой отрываются без ожидания.
        /// Особый случай — та же нога второй раз подряд: так бывает, когда очередь отдана
        /// соседке, вышедшей за длину ноги. Тогда ждать надо наименьший интервал походки,
        /// а не целый цикл: у двуногого это ровно тот полупериод, что был и до обобщения.
        /// </remarks>
        private float GapToNextLift()
        {
            if (_lastLeg == NO_LEG)
                return 0f;

            if (_nextLeg == _lastLeg)
                return SmallestGap();

            return Fraction(PhaseOf(_nextLeg) - _lastLiftPhase);
        }

        /// <summary>Наименьший ненулевой интервал между фазами ног идущей походки.</summary>
        private float SmallestGap()
        {
            float smallest = 1f;

            for (int first = 0; first < LegCount; first++)
            {
                for (int second = 0; second < LegCount; second++)
                {
                    float gap = Fraction(PhaseOf(second) - PhaseOf(first));

                    if (gap > 0f && gap < smallest)
                        smallest = gap;
                }
            }

            return smallest;
        }

        private static float Fraction(float value)
        {
            return value - math.floor(value);
        }

        /// <summary>Следующая нога по циклу: по возрастанию фазы, равные — по номеру.</summary>
        private int NextInCycle(int leg)
        {
            float phase = PhaseOf(leg);
            int next = NO_LEG;

            for (int candidate = 0; candidate < LegCount; candidate++)
            {
                bool isAfter = PhaseOf(candidate) > phase || (PhaseOf(candidate) == phase && candidate > leg);

                if (isAfter && (next == NO_LEG || IsEarlierInCycle(candidate, next)))
                    next = candidate;
            }

            return next == NO_LEG ? FirstInCycle() : next;
        }

        /// <summary>Нога, чья фаза идёт первой после заданной точки цикла.</summary>
        private int LegAfterPhase(float phase)
        {
            int next = NO_LEG;

            for (int candidate = 0; candidate < LegCount; candidate++)
            {
                if (PhaseOf(candidate) > phase && (next == NO_LEG || IsEarlierInCycle(candidate, next)))
                    next = candidate;
            }

            return next == NO_LEG ? FirstInCycle() : next;
        }

        private int FirstInCycle()
        {
            int first = 0;

            for (int candidate = 1; candidate < LegCount; candidate++)
            {
                if (IsEarlierInCycle(candidate, first))
                    first = candidate;
            }

            return first;
        }

        private bool IsEarlierInCycle(int leg, int other)
        {
            return PhaseOf(leg) < PhaseOf(other) || (PhaseOf(leg) == PhaseOf(other) && leg < other);
        }

        /// <remarks>
        /// В воздухе стопы поджимаются под таз: без поджатия персонаж в прыжке выглядит
        /// висящим на выпрямленных ногах. Догон сглаженный, поэтому отрыв от земли
        /// не выглядит рывком стоп к телу.
        /// </remarks>
        private static void Chase(ref Foot foot, float3 desired, float bodyYaw, float deltaTime, CharacterAnimationSettings settings)
        {
            foot.Mode = FootMode.Chasing;
            foot.Rendered = FootStepper.SmoothedTowards(foot.Rendered, desired, deltaTime, settings.Legs.ChaseTimeConstant);
            foot.RenderedYaw = FootStepper.SmoothedAngleTowards(foot.RenderedYaw, bodyYaw, deltaTime, settings.Legs.ChaseTimeConstant);
            foot.Position = foot.Rendered;
            foot.Yaw = foot.RenderedYaw;
        }

        /// <summary>
        /// Пересчитывает ограничения цели переноса в системе координат ожидаемого приземления.
        /// </summary>
        /// <remarks>
        /// Цель выбирается при отрыве, но за время переноса корпус успевает уехать и довернуть.
        /// Обрезать её длиной ноги относительно текущего таза нельзя: так упреждение движения
        /// исчезает уже на следующем кадре. Поэтому и анатомический предел, и поперечная граница
        /// считаются от прогнозируемого положения тела в конце оставшегося переноса. У бокового
        /// приставного и быстрого диагонального шага своя явная расстановка стоп, поэтому
        /// граница по соседке им не нужна.
        /// </remarks>
        private void UpdateStepTargetConstraints(
            int leg,
            quaternion rotation,
            float3 velocity,
            float deltaTime,
            in CharacterProportions body,
            float swingShare,
            CharacterAnimationSettings settings)
        {
            ref Foot foot = ref _feet[leg];

            if (foot.Mode != FootMode.Stepping || foot.IsLanding)
                return;

            float remainingSwing = math.max(foot.SwingSeconds * (1f - foot.Phase) - deltaTime, 0f);
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 futureRoot = _pairRoots[PairOf(leg)] + horizontal * remainingSwing;
            float3 futureHip = futureRoot + new float3(0f, body.HipHeight, 0f);
            float speed = math.length(horizontal);
            bool isCappedDiagonal = FootStepper.IsGaitAtReachLimit(speed, body, swingShare, settings)
                && FootStepper.IsDiagonalMovement(velocity, rotation);

            if (FootStepper.IsSidewaysMovement(velocity, rotation) == false && isCappedDiagonal == false)
            {
                foot.SwingTo = FootStepper.ClampedBesideOther(
                    foot.SwingTo,
                    _feet[PartnerOf(leg)].Position,
                    futureRoot,
                    rotation,
                    SideSignOf(leg),
                    body);
            }

            foot.SwingTo = FootStepper.ConstrainedToJoint(
                foot.SwingTo,
                futureHip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth);
        }

        private static void Advance(ref Foot foot, float deltaTime)
        {
            if (foot.Mode != FootMode.Stepping)
                return;

            foot.Phase += deltaTime / math.max(foot.SwingSeconds, math.EPSILON);

            if (foot.Phase < 1f)
                return;

            Plant(ref foot, foot.SwingTo, foot.SwingToYaw);
        }

        /// <remarks>
        /// Триггеров шага два: стопа отошла от дома дальше порога <b>или</b> корпус
        /// развернулся дальше предела относительно курса стопы. Второй нужен для разворота
        /// на месте: там тело крутится, а расстояние до дома почти не меняется.
        ///
        /// Поверх обоих стоит запрет шагать чаще предельной частоты. Без него на бегу
        /// порог по расстоянию закрывался бы за два кадра и нога уходила бы в перенос
        /// без остановки: ноги мелькали бы двадцать раз в секунду. Остаток разницы между
        /// скоростью тела и тем, что успевают ноги, гасит ограничение вылета — то есть
        /// опорная стопа скользит.
        ///
        /// Обычно обе ноги пары одновременно в переносе быть не могут: персонаж не
        /// подпрыгивает на каждом шаге. Но на бегу фаза полёта нормальна, и отставшей стопе
        /// разрешается пойти в перенос, не дожидаясь соседки.
        /// </remarks>
        private static bool TryStartStep(
            ref Foot foot,
            Foot partner,
            float3 home,
            float sideSign,
            float3 root,
            quaternion rotation,
            float3 velocity,
            float bodyYaw,
            float turnRate,
            float3 hip,
            in CharacterProportions body,
            float swingSeconds,
            float swingShare,
            IWorld world,
            CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
                return false;

            // Стопа, вышедшая за длину ноги, шагает немедленно — мимо запрета на частый шаг
            // и мимо очереди за соседкой. Иначе её начинает тащить ограничением вылета,
            // и это выглядит как опорная нога, скользящая по земле со скоростью тела.
            bool isOutOfReach = IsOutOfReach(foot, hip, rotation, body);

            if (isOutOfReach == false && foot.SinceStep < 2f / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON))
                return false;

            float drift = math.distance(foot.Position, home);
            float yawDrift = math.abs(FootStepper.WrappedAngle(bodyYaw - foot.Yaw));
            float reach = FootStepper.StepReachOf(home, velocity, root, rotation, body);
            float halfStep = FootStepper.HalfStepLengthOf(math.length(new float3(velocity.x, 0f, velocity.z)), reach, body, swingShare, settings);

            bool hasDrifted = drift > halfStep;
            bool hasTurned = yawDrift > math.radians(settings.Legs.MaxFootYawDrift);

            if (hasDrifted == false && hasTurned == false)
                return false;

            // Обе ноги пары в переносе разом — это фаза полёта, и она бывает только на бегу.
            // Признак бега здесь не скорость в метрах, а то, что шаг упёрся в анатомический
            // предел: пока нога успевает шагать нужной длиной, двойная опора обязана быть.
            bool isOutrunningTheLegs = halfStep >= FootStepper.UsableStepReachOf(reach, settings) - math.EPSILON;
            bool isFarBehind = isOutrunningTheLegs && drift > halfStep * settings.Legs.FlightThresholdShare;

            if (partner.Mode == FootMode.Stepping && isFarBehind == false && isOutOfReach == false)
                return false;

            foot.SwingFrom = foot.Rendered;
            foot.SwingFromYaw = foot.RenderedYaw;
            foot.SwingFromPitch = foot.Pitch;
            foot.IsLanding = false;
            foot.SwingTo = FootStepper.StepTargetOf(world, home, velocity, root, rotation, partner.Position, sideSign, true, body, swingSeconds, swingShare, settings);
            foot.SwingToYaw = PlantYawOf(bodyYaw, turnRate, settings);
            foot.SwingSeconds = swingSeconds;
            foot.ArcHeight = settings.Legs.SwingArcHeight;
            foot.Phase = 0f;
            foot.Mode = FootMode.Stepping;

            return true;
        }

        /// <summary>Вышла ли логическая точка опоры ноги за достижимое от её пояса множество.</summary>
        private bool IsOutOfReach(int leg, in CharacterProportions body)
        {
            return IsOutOfReach(_feet[leg], _hips[PairOf(leg)], _rotation, body);
        }

        /// <summary>Достала ли нога до своего предела так, что отрисовку уже подтягивает.</summary>
        /// <remarks>
        /// Меряется тем же ограничением, каким правится отрисовка, а не расстоянием до таза.
        /// Разница между ними и была причиной проскальзывания на стрейфе: сфера длины ноги
        /// ещё не нарушена, а поперечный вылет уже съел весь продольный запас
        /// (<c>forwardBudget = sqrt(horizontal² - lateral²)</c>), и стопу тянет вперёд рывком —
        /// у корня квадратного возле нуля производная бесконечна. Порог в сантиметр нужен
        /// затем, что подтягивание на доли миллиметра идёт почти всегда и шагать от него
        /// значит мельтешить.
        /// </remarks>
        private static bool IsOutOfReach(Foot foot, float3 hip, quaternion rotation, in CharacterProportions body)
        {
            const float ALLOWED_PULL = 0.01f;

            float3 constrained = FootStepper.ConstrainedToJoint(
                foot.Position,
                hip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth);

            return math.distance(constrained, foot.Position) > ALLOWED_PULL;
        }

        /// <summary>
        /// Курс, с которым стопа встанет: курс корпуса плюс небольшой доворот в сторону
        /// разворота.
        /// </summary>
        private static float PlantYawOf(float bodyYaw, float turnRate, CharacterAnimationSettings settings)
        {
            float lead = turnRate * settings.Legs.FootTurnLeadSeconds;
            float limit = math.radians(settings.Legs.MaxFootYawOffsetDegrees);

            return bodyYaw + math.clamp(lead, -limit, limit);
        }

        private static void Render(ref Foot foot)
        {
            if (foot.Mode != FootMode.Stepping)
            {
                foot.Rendered = foot.Position;
                foot.RenderedYaw = foot.Yaw;

                return;
            }

            foot.Rendered = FootStepper.SwingPositionOf(foot.SwingFrom, foot.SwingTo, foot.Phase, foot.ArcHeight);
            foot.RenderedYaw = foot.SwingFromYaw + FootStepper.WrappedAngle(foot.SwingToYaw - foot.SwingFromYaw) * math.saturate(foot.Phase);
        }

        /// <summary>
        /// Доворачивает носок к нужному углу: вниз в воздухе и на отталкивании, в ноль
        /// на опоре.
        /// </summary>
        private static void ApplyPitch(ref Foot foot, float deltaTime, CharacterAnimationSettings settings)
        {
            if (foot.Mode == FootMode.Stepping)
            {
                // Напрямую, без сглаживания: перенос идёт две-шесть тиков, и сглаживание
                // за это время до нужного угла просто не доходит — перекат выглядел вялым.
                //
                // Приземление разворачивает носок из воздушного угла в плоскую стопу одним
                // движением. Отталкивание тут накладывать нельзя: стопа приходит из воздуха
                // уже с опущенным носком, и угол отталкивания сначала дёргает её вверх,
                // а потом опускает — два движения вместо одного.
                foot.Pitch = foot.IsLanding
                    ? math.lerp(foot.SwingFromPitch, 0f, math.saturate(foot.Phase))
                    : math.radians(settings.Legs.PushOffPitchDegrees) * (1f - math.saturate(foot.Phase));

                return;
            }

            float desired = foot.Mode == FootMode.Chasing ? math.radians(settings.Legs.AirToePitchDegrees) : 0f;

            foot.Pitch = FootStepper.SmoothedAngleTowards(foot.Pitch, desired, deltaTime, settings.Legs.PitchTimeConstant);
        }

        /// <summary>Прокручивает фазу походки по уже выбранному линейному или угловому периоду.</summary>
        private void AdvanceGaitPhase(float gaitPeriod, float deltaTime)
        {
            float phaseDelta = deltaTime / math.max(gaitPeriod, math.EPSILON);

            _gaitPhase += phaseDelta;
            _stepPhaseProgress = math.min(_stepPhaseProgress + phaseDelta, 1f);

            if (_gaitPhase >= 1f)
                _gaitPhase -= math.floor(_gaitPhase);
        }

        /// <summary>Начинает общий цикл с ноги, соответствующей направлению движения.</summary>
        private void BeginStepSequence(int leadingLeg)
        {
            _nextLeg = leadingLeg;
            _lastLeg = NO_LEG;
            _stepPhaseProgress = 1f;
            _hasStepSequence = true;
        }

        /// <summary>
        /// Выбирает ведущую ногу: для приставного шага — первую по циклу ногу со стороны
        /// движения, для продольного движения — первую по циклу левую как стабильное начало.
        /// </summary>
        private int LeadingLegOf(float3 velocity, quaternion rotation)
        {
            float3 local = math.mul(math.inverse(rotation), new float3(velocity.x, 0f, velocity.z));
            int side = LEFT;

            if (math.abs(local.x) > math.abs(local.z))
                side = local.x >= 0f ? RIGHT : LEFT;

            int leading = side;

            for (int leg = side + LEGS_PER_PAIR; leg < LegCount; leg += LEGS_PER_PAIR)
            {
                if (IsEarlierInCycle(leg, leading))
                    leading = leg;
            }

            return leading;
        }

        private void ResetStepSequence()
        {
            _gaitPhase = 0f;
            _stepPhaseProgress = 1f;
            _nextLeg = FirstInCycle();
            _lastLeg = NO_LEG;
            _hasStepSequence = false;
        }

        private void Remember(float3 root, float bodyYaw)
        {
            _previousRoot = root;
            _previousBodyYaw = bodyYaw;
        }

        /// <summary>Что стопа делает в этом кадре.</summary>
        private enum FootMode
        {
            /// <summary>Стоит на земле. Точка не меняется вообще.</summary>
            Planted = 0,

            /// <summary>Идёт по дуге в найденную цель за отведённое время.</summary>
            Stepping = 1,

            /// <summary>Сглаженно тянется к желаемой точке: воздух и приземление.</summary>
            Chasing = 2
        }

        /// <summary>Одна стопа: где стоит, куда переносится и насколько перенос прошёл.</summary>
        private struct Foot
        {
            /// <summary>Точка, в которой стопа стоит. Пока нога опорная, не меняется вовсе.</summary>
            public float3 Position;

            public float3 SwingFrom;

            public float3 SwingTo;

            public float SwingFromYaw;

            public float SwingToYaw;

            /// <summary>Длительность текущего переноса: считается от скорости тела.</summary>
            public float SwingSeconds;

            /// <summary>Высота дуги текущего переноса. У приземления нулевая.</summary>
            public float ArcHeight;

            /// <summary>Доля пройденного переноса.</summary>
            public float Phase;

            /// <summary>Сколько прошло с последней постановки. По нему ограничена частота шагов.</summary>
            public float SinceStep;

            /// <summary>
            /// Идёт ли перенос на землю после полёта, а не обычный шаг.
            /// </summary>
            /// <remarks>
            /// Различать обязательно. У обычного шага стопа уходит с носка и приземляется
            /// плашмя — угол носка задаётся отталкиванием. У приземления носок, наоборот,
            /// приходит из воздуха уже опущенным, и накладывать на него отталкивание значит
            /// показать два движения подряд: сначала рывок на носок, потом доворот плашмя.
            /// Ровно это и было видно на приёмке.
            /// </remarks>
            public bool IsLanding;

            /// <summary>Угол носка в начале переноса. Из него приземление разворачивает стопу в плоскую.</summary>
            public float SwingFromPitch;

            /// <summary>Курс стопы, с которым она стоит.</summary>
            public float Yaw;

            public FootMode Mode;

            /// <summary>Точка для отрисовки: у опорной ноги равна <see cref="Position"/>.</summary>
            public float3 Rendered;

            /// <summary>Курс для отрисовки: у опорной ноги равен <see cref="Yaw"/>.</summary>
            public float RenderedYaw;

            /// <summary>Угол носка вниз. Сглаживается всегда, включая опорную стопу.</summary>
            public float Pitch;
        }
    }
}

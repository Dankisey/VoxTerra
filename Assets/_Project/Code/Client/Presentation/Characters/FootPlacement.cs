using System;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Постановка стоп одного существа: где стоят, какие в переносе и что делать без опоры.</summary>
    /// <remarks>
    /// Состояние живёт здесь, а не в компонентах: по сети не едет и в игре ничего не решает (<c>decisions.md</c>).
    /// Правила: опорная стопа не двигается; стопа всегда ниже таза и в пределах длины ноги — последним
    /// действием (<see cref="ApplyConstraints"/>). Одна общая фаза назначает отрывы всех ног, и одно событие —
    /// приземление или поворот — не срывает их с земли разом. Ноги разложены парами по поясам
    /// (<see cref="LegPairLayout"/>); двуногий — один пояс и фазы 0 и 0.5, и шагает побитово как до обобщения.
    /// </remarks>
    public sealed class FootPlacement
    {
        /// <summary>«Отдых» стоп при первой постановке: больше периода, чтобы запрет частого шага не задержал первый.</summary>
        private const float INITIAL_REST_SECONDS = 10f;

        /// <summary>Номер левой ноги первой пары. Левые чётные, правые нечётные.</summary>
        private const int LEFT = 0;

        private const int RIGHT = 1;
        private const int LEGS_PER_PAIR = 2;
        private const int FIRST_PAIR = 0;
        private const int BIPED_PAIR_COUNT = 1;
        private const int SINGLE_PAIR = 1;

        /// <summary>«Ни одной ноги»: очередь только что начата, и прошлого отрыва нет.</summary>
        private const int NO_LEG = -1;

        private const float LEFT_SIDE = -1f;
        private const float RIGHT_SIDE = 1f;
        private const float BODY_CENTER = 0f;
        private const float FULL_DRIFT = 1f;
        private const float FULL_PHASE = 1f;
        private const float EVEN_SHARE = 0.5f;
        private const float MOVES_ALONE = 1f;
        private const float STANDS_STILL = 0f;
        private const float NO_SHIFT = 0f;
        private const bool IS_GROUNDED_TARGET = true;
        private const bool FORCED = true;
        private const bool NOT_FORCED = false;

        /// <summary>За период ноги встают две стопы: наименьший интервал одной ноги — два шага общей частоты.</summary>
        private const float STEPS_PER_PERIOD = 2f;

        /// <summary>Запас сравнения фазы с воротами очереди: доля периода накапливается сложением и гуляет в последнем бите.</summary>
        private const float PHASE_GATE_TOLERANCE = 0.0001f;

        /// <summary>Ближе этого к дому стопа считается вернувшейся после остановки, метры.</summary>
        private const float RETURNED_HOME_DRIFT = 0.01f;

        /// <summary>Насколько высота пояса обязана сойтись с опорой, чтобы прыжок пояса кончился, метры.</summary>
        private const float HOP_SETTLED_HEIGHT = 0.02f;

        /// <summary>С какого остатка перепада прыжок пояса кончается: хвост экспоненты держал лапы поджатыми треть секунды.</summary>
        private const float HOP_LANDING_HEIGHT = 0.1f;

        /// <summary>Шаг поиска кромки уступа вдоль направления подъёма, метры.</summary>
        private const float LEDGE_SEARCH_STEP = 0.1f;

        /// <summary>Щуп кромки идёт от высоты над телом до той же глубины под ним: тело может быть и внизу, и уже наверху.</summary>
        private const float LEDGE_PROBE_SPANS = 2f;

        /// <summary>Наименьшая доля полушага для отрыва на старте: иначе нога отрывалась от миллиметра сглаживания.</summary>
        private const float STARTUP_MIN_DRIFT_SHARE = 0.1f;

        /// <summary>Фазы двуногого без набора походок: левая в начале цикла, правая в середине.</summary>
        private static readonly float[] BipedPhases = { 0f, 0.5f };

        /// <summary>Походки вида. Пусто у двуногого — ему хватает одной, из настроек ног.</summary>
        private readonly GaitSet _gaits;

        private readonly FootState[] _feet;
        private readonly float3[] _homes;
        private readonly float3[] _hips;
        private readonly float3[] _pairRoots;
        private readonly float[] _pairHeights;
        private readonly bool[] _pairHops;
        private readonly bool[] _pairLandings;
        private readonly float[] _supportShifts;
        private readonly float3[] _previousPairRoots;
        private readonly float3[] _pairVelocities;
        private readonly bool[] _isSteppedOutOfTurn;
        private readonly LegPairLayout[] _singlePair = new LegPairLayout[SINGLE_PAIR];
        private readonly SteadyTurnTracker _steadyTurn = new SteadyTurnTracker();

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
        private bool _isStartingUp;
        private int _startupLifts;
        private float _startupPhase;
        private bool _wasAirborne;
        private float _stoppingSwingSeconds;

        /// <summary>Нога, которая переносится на уступ, пока тело всходит на ступень. <see cref="NO_LEG"/> — подъёма нет.</summary>
        private int _ledgeLeg = NO_LEG;

        /// <summary>Куда тело всходит на ступень — из симуляции. Ноль вне подъёма.</summary>
        private float3 _stepUpDirection;

        /// <summary>Вторая нога уже пошла на уступ.</summary>
        private bool _isTrailingOnLedge;

        /// <summary>Двуногий: одна пара ног и одна походка с долей переноса из настроек ног.</summary>
        public FootPlacement()
            : this(null, BIPED_PAIR_COUNT)
        {
        }

        /// <summary>Существо с набором походок. Число ног — из фаз походок, обязано быть чётным.</summary>
        public FootPlacement(GaitSet gaits)
            : this(gaits, PairCountOf(gaits))
        {
        }

        private FootPlacement(GaitSet gaits, int pairCount)
        {
            int legCount = pairCount * LEGS_PER_PAIR;

            _gaits = gaits;
            _feet = new FootState[legCount];
            _homes = new float3[legCount];
            _hips = new float3[pairCount];
            _pairRoots = new float3[pairCount];
            _pairHeights = new float[pairCount];
            _pairHops = new bool[pairCount];
            _pairLandings = new bool[pairCount];
            _supportShifts = new float[pairCount];
            _previousPairRoots = new float3[pairCount];
            _pairVelocities = new float3[pairCount];
            _isSteppedOutOfTurn = new bool[legCount];
        }

        public int LegCount => _feet.Length;

        /// <summary>Сколько поясов — пар «левая, правая».</summary>
        public int PairCount => _hips.Length;

        /// <summary>Какая походка из набора идёт. У двуногого без набора всегда ноль.</summary>
        public int GaitIndex => _gaitIndex;

        /// <summary>Точка щиколотки левой стопы первой пары для отрисовки в этом кадре.</summary>
        public float3 LeftFoot => FootOf(LEFT);

        public float3 RightFoot => FootOf(RIGHT);
        public float LeftYaw => FootYawOf(LEFT);
        public float RightYaw => FootYawOf(RIGHT);
        public float LeftPitch => FootPitchOf(LEFT);
        public float RightPitch => FootPitchOf(RIGHT);

        /// <summary>Фаза походки: на отрыве ноги равна её фазе в походке, между отрывами едет по периоду.</summary>
        /// <remarks>От неё идут мах рук и качание корпуса; защёлкивается на отрывах, чтобы не жить своей жизнью.</remarks>
        public float GaitPhase => _gaitPhase;

        /// <summary>Скорость видимого тела по смещению корня за кадр: вторичное движение отвечает экрану, а не симуляции.</summary>
        public float3 BodyVelocity => _bodyVelocity;

        /// <summary>Летит ли существо — флаг из симуляции.</summary>
        public bool IsAirborne => _wasAirborne;

        public bool IsStepping => CountStepping() > 0;
        public bool IsLeftPlanted => IsPlanted(LEFT);
        public bool IsRightPlanted => IsPlanted(RIGHT);
        public float3 LeftHome => FootHomeOf(LEFT);
        public float3 RightHome => FootHomeOf(RIGHT);

        /// <summary>Тазовый сустав первой пары: от него считаются ограничения её ног.</summary>
        public float3 Hip => HipOf(FIRST_PAIR);

        public float3 FootOf(int leg)
        {
            return _feet[leg].Rendered;
        }

        public float FootYawOf(int leg)
        {
            return _feet[leg].RenderedYaw;
        }

        /// <summary>Угол носка стопы вниз, радианы.</summary>
        public float FootPitchOf(int leg)
        {
            return _feet[leg].Pitch;
        }

        public bool IsPlanted(int leg)
        {
            return _feet[leg].Mode == FootMode.Planted;
        }

        /// <summary>Дом стопы — точка, к которой её тянет тело. Наружу ради гизмо.</summary>
        public float3 FootHomeOf(int leg)
        {
            return _homes[leg];
        }

        /// <summary>Перепрыгивает ли пояс перепад опоры: его стопы поджаты в воздухе.</summary>
        public bool IsPairHopping(int pair)
        {
            return _pairHops[pair];
        }

        /// <summary>Сустав пояса в мире — таз или плечи.</summary>
        public float3 HipOf(int pair)
        {
            return _hips[pair];
        }

        /// <summary>Один кадр постановки двуногого. Корень — ступни, поворот — курс корпуса.</summary>
        /// <param name="isGrounded">Флаг опоры из симуляции: щуп объявлял приземление за метр до касания.</param>
        public void Update(
            float3 root,
            quaternion rotation,
            in CharacterProportions body,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            _singlePair[FIRST_PAIR] = new LegPairLayout(0f, body);

            Place(root, rotation, _singlePair, SupportOf(isGrounded), deltaTime, world, settings);
        }

        /// <summary>Кадр двуногого, который всходит на ступень: симуляция держит его не на земле, но это и не полёт.</summary>
        /// <remarks>Ведущая стопа переносится на верх уступа, вторая держит опору внизу и встаёт следом.</remarks>
        /// <param name="stepDirection">Куда тело всходит — направление подъёма из симуляции.</param>
        public void UpdateSteppingUp(
            float3 root,
            quaternion rotation,
            in CharacterProportions body,
            float3 stepDirection,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            _singlePair[FIRST_PAIR] = new LegPairLayout(0f, body);
            _stepUpDirection = stepDirection;

            Place(root, rotation, _singlePair, BodySupport.StepUp, deltaTime, world, settings);
        }

        /// <summary>Один кадр постановки существа с любым числом поясов.</summary>
        /// <param name="pairs">Пояса спереди назад; их число обязано совпадать с <see cref="PairCount"/>.</param>
        public void Update(
            float3 root,
            quaternion rotation,
            LegPairLayout[] pairs,
            bool isGrounded,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            Place(root, rotation, pairs, SupportOf(isGrounded), deltaTime, world, settings);
        }

        private static BodySupport SupportOf(bool isGrounded)
        {
            return isGrounded ? BodySupport.Ground : BodySupport.Air;
        }

        private void Place(
            float3 root,
            quaternion rotation,
            LegPairLayout[] pairs,
            BodySupport support,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            if (pairs.Length != PairCount)
                throw new ArgumentException("Шагатель собран на " + PairCount + " пар ног, а пришло " + pairs.Length + ".", nameof(pairs));

            float3 shift = root - _previousRoot;
            float bodyYaw = MovementStep.YawOf(rotation);
            bool isTeleport = math.length(shift) > settings.Legs.TeleportThreshold;
            bool isGrounded = support != BodySupport.Air;

            _rotation = rotation;
            _timingPair = TimingPairOf(pairs);

            bool isReset = _isInitialized == false || isTeleport;

            UpdatePairs(root, rotation, pairs, isGrounded, isReset, deltaTime, world, settings);
            UpdateHomes(rotation, pairs, isGrounded, world, settings);

            if (isReset)
            {
                ResetPlacement(root, bodyYaw);

                return;
            }

            float3 previousVelocity = _bodyVelocity;
            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;
            _bodyVelocity = velocity;

            for (int pair = 0; pair < PairCount; pair++)
                _pairVelocities[pair] = PairVelocityOf(pair, pairs[pair], velocity, deltaTime);

            float turnRate = deltaTime > 0f ? FootStepper.WrappedAngle(bodyYaw - _previousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);
            _steadyTurn.Track(turnRate, deltaTime, settings.Legs.SteadyTurnTimeConstant);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float previousBodySpeed = math.length(new float3(previousVelocity.x, 0f, previousVelocity.z));

            SelectGait(bodySpeed);

            float swingShare = SwingShareOf(settings);
            CharacterProportions timingBody = pairs[_timingPair].Body;
            float gaitPeriod = FootStepper.GaitPeriodOf(bodySpeed, PacingTurnRateOf(turnRate), timingBody, swingShare, settings);
            float swingSeconds = FootStepper.SwingSecondsForPeriod(gaitPeriod, swingShare, settings);

            for (int leg = 0; leg < LegCount; leg++)
                _feet[leg].SinceStep += deltaTime;

            if (isGrounded == false)
            {
                _ledgeLeg = NO_LEG;
                UpdateAirborne(rotation, bodyYaw, pairs, deltaTime, settings);

                return;
            }

            StepFrame frame = new StepFrame(rotation, bodyYaw, turnRate, _steadyTurn.TurnRate, pairs, swingSeconds, swingShare, gaitPeriod, world, settings);
            bool isSteppingUp = support == BodySupport.StepUp && TryStepUp(frame, root, deltaTime);

            if (isSteppingUp)
                return;

            FinishSteppingUp();

            GroundedMotion motion = new GroundedMotion(velocity, bodySpeed, previousBodySpeed, gaitPeriod, deltaTime, timingBody);

            UpdateGrounded(frame, motion);
        }

        /// <remarks>
        /// Тело идёт на уступ вверх и вперёд, и очередь по скорости тела тут не годится. Ведущая стопа один раз
        /// переносится на верх уступа; вторая держит опору внизу, растянутая дальше обычной длины ноги, и встаёт
        /// на уступ, как только ведущая на нём или растяжки не хватает. Уступа впереди не нашлось — ложь, и кадр
        /// идёт как на земле.
        /// </remarks>
        private bool TryStepUp(in StepFrame frame, float3 root, float deltaTime)
        {
            bool hasLedgeStep = _ledgeLeg != NO_LEG || TryStartLedgeStep(frame, root);

            if (hasLedgeStep == false)
                return false;

            _wasAirborne = false;
            _isStoppingRecovery = false;

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.Advance(ref _feet[leg], deltaTime);

            TryStartTrailingLedgeStep(frame, root);

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.Render(ref _feet[leg]);

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.ApplyPitch(ref _feet[leg], deltaTime, frame.Settings);

            ApplyConstraints(frame.Pairs, frame.Settings);

            return true;
        }

        private bool TryStartLedgeStep(in StepFrame frame, float3 root)
        {
            int leg = LedgeLegOf();

            if (TryFindLedgeTarget(leg, root, root.y, frame, out float3 target) == false)
                return false;

            FootMotion.StartLedgeStep(ref _feet[leg], target, frame.BodyYaw, frame.Settings.Legs.StepUpSwingSeconds, frame.Settings);
            _ledgeLeg = leg;
            _isTrailingOnLedge = false;
            ReplantWhereDrawn();

            return true;
        }

        /// <summary>Опорная стопа, которую ходьба уже подтягивала за телом, встаёт там, где нарисована.</summary>
        /// <remarks>Растянутая нога вернула бы её к старой точке постановки — стопа прыгнула бы назад.</remarks>
        private void ReplantWhereDrawn()
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                FootState foot = _feet[leg];

                if (foot.Mode != FootMode.Planted)
                    continue;

                float3 drawnOnGround = new float3(foot.Rendered.x, foot.Position.y, foot.Rendered.z);
                FootMotion.Plant(ref _feet[leg], drawnOnGround, foot.Yaw);
            }
        }

        /// <summary>Вторая нога идёт на уступ, когда ведущая уже стоит на нём или опору внизу не удержать и растянутой.</summary>
        private void TryStartTrailingLedgeStep(in StepFrame frame, float3 root)
        {
            int trailing = PartnerOf(_ledgeLeg);
            bool isTrailingPlanted = _feet[trailing].Mode == FootMode.Planted;

            if (_isTrailingOnLedge || isTrailingPlanted == false)
                return;

            bool isLeadOnLedge = _feet[_ledgeLeg].Mode == FootMode.Planted;
            CharacterProportions body = frame.Pairs[PairOf(trailing)].Body;
            float stretchedReach = StretchedReachOf(body, frame.Settings);
            bool isOverstretched = math.distance(_feet[trailing].Position, _hips[PairOf(trailing)]) > stretchedReach;

            if (isLeadOnLedge == false && isOverstretched == false)
                return;

            float trailingGround = _feet[trailing].Position.y - body.AnkleHeight;

            if (TryFindLedgeTarget(trailing, root, trailingGround, frame, out float3 target) == false)
                return;

            FootMotion.StartLedgeStep(ref _feet[trailing], target, frame.BodyYaw, frame.Settings.Legs.StepUpSwingSeconds, frame.Settings);
            _isTrailingOnLedge = true;
        }

        /// <summary>Нога, которая встаёт на уступ первой: уже поднятая в переносе, иначе очередная.</summary>
        private int LedgeLegOf()
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_feet[leg].Mode == FootMode.Stepping)
                    return leg;
            }

            return _nextLeg;
        }

        /// <summary>Точка на верху уступа для стопы: за кромкой по направлению подъёма из симуляции, на её стороне стойки.</summary>
        /// <remarks>
        /// Подъём начинается до стены, поэтому кромку ищем шагами вдоль направления, а не на фиксированном вылете.
        /// Кромка — первая точка, где опора выше обычного подъёма стопы над той, на которой она стоит.
        /// </remarks>
        /// <param name="baseGround">Опора, с которой стопа уходит на уступ.</param>
        private bool TryFindLedgeTarget(int leg, float3 root, float baseGround, in StepFrame frame, out float3 target)
        {
            target = root;
            LegAnimationSettings legs = frame.Settings.Legs;
            CharacterProportions body = frame.Pairs[PairOf(leg)].Body;
            float3 side = math.mul(frame.Rotation, new float3(SideSignOf(leg) * body.StanceHalfWidth, 0f, 0f));
            float searchDistance = legs.StepUpSearchDistance * body.Scale;
            int probes = (int)math.ceil(searchDistance / LEDGE_SEARCH_STEP);

            for (int probe = 0; probe <= probes; probe++)
            {
                float3 point = root + _stepUpDirection * (probe * LEDGE_SEARCH_STEP) + side;

                if (TryFindGroundAbove(point, root.y, baseGround, legs, frame.World, out float _) == false)
                    continue;

                float3 onLedge = point + _stepUpDirection * (legs.StepUpFootPastEdge * body.Scale);

                if (TryFindGroundAbove(onLedge, root.y, baseGround, legs, frame.World, out float ledgeTop) == false)
                    return false;

                target = new float3(onLedge.x, ledgeTop + body.AnkleHeight, onLedge.z);

                return true;
            }

            return false;
        }

        /// <summary>Есть ли под точкой опора выше той, на которую стопа поднимается обычным шагом.</summary>
        /// <param name="bodyHeight">Высота ступней тела: от неё сверху вниз ищется опора.</param>
        /// <param name="baseGround">Опора, с которой стопа уходит.</param>
        private static bool TryFindGroundAbove(float3 point, float bodyHeight, float baseGround, LegAnimationSettings legs, IWorld world, out float ground)
        {
            float3 probeFrom = new float3(point.x, bodyHeight + legs.GroundProbeDown, point.z);
            bool hasGround = FootStepper.TryFindGround(world, probeFrom, 0f, legs.GroundProbeDown * LEDGE_PROBE_SPANS, out ground);

            return hasGround && ground > baseGround + legs.MaxFootRise;
        }

        /// <remarks>Нога, ещё не вставшая на уступ, идёт следующей: очередь начинается с неё.</remarks>
        private void FinishSteppingUp()
        {
            if (_ledgeLeg == NO_LEG)
                return;

            int next = _isTrailingOnLedge ? _ledgeLeg : PartnerOf(_ledgeLeg);

            BeginStepSequence(next);
            _ledgeLeg = NO_LEG;
            _isTrailingOnLedge = false;
        }

        /// <summary>Длина растянутой ноги при подъёме на ступень: опорная держит опору внизу, переносимая тянется к уступу.</summary>
        /// <remarks>
        /// Видимых бедра и голени нет, поэтому ногу можно тянуть дальше кости: у всходящего на ступень всегда
        /// есть опора. Правило пользователя от 2026-10-04.
        /// </remarks>
        private static float StretchedReachOf(in CharacterProportions body, CharacterAnimationSettings settings)
        {
            return math.max(body.LegReach, settings.Legs.StepUpLegReach * body.Scale);
        }

        /// <summary>Разворот, от которого считается темп походки.</summary>
        /// <remarks>
        /// Двуногий берёт мгновенный: так его разворот на месте принят глазами. Существу с поясами, вынесенными
        /// от корня, рывок курса на один кадр сокращал период на этот кадр, и лапы начинали семенить.
        /// </remarks>
        private float PacingTurnRateOf(float turnRate)
        {
            return PairCount > BIPED_PAIR_COUNT ? _steadyTurn.TurnRate : turnRate;
        }

        /// <summary>Сколько поясов описывает набор походок: половина числа фаз.</summary>
        /// <remarks>Ошибка авторинга ловится здесь, при создании, а не ногой, повисшей без пары.</remarks>
        private static int PairCountOf(GaitSet gaits)
        {
            if (gaits == null || gaits.Count == 0)
                throw new ArgumentException("У набора походок нет ни одной походки.", nameof(gaits));

            int legCount = gaits[0].Phases.Count;
            bool isPaired = legCount > 0 && legCount % LEGS_PER_PAIR == 0;

            if (isPaired == false)
                throw new ArgumentException("Ног в походке «" + gaits[0].Name + "» " + legCount + ", а шагатель раскладывает их парами.", nameof(gaits));

            for (int index = 1; index < gaits.Count; index++)
            {
                if (gaits[index].Phases.Count != legCount)
                    throw new ArgumentException("Походки «" + gaits[0].Name + "» и «" + gaits[index].Name + "» знают разное число ног.", nameof(gaits));
            }

            return legCount / LEGS_PER_PAIR;
        }

        private void UpdatePairs(
            float3 root,
            quaternion rotation,
            LegPairLayout[] pairs,
            bool isGrounded,
            bool isReset,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            for (int pair = 0; pair < PairCount; pair++)
            {
                _previousPairRoots[pair] = _pairRoots[pair];
                _pairRoots[pair] = PairRootOf(root, rotation, pairs[pair].ForwardOffset);
                _pairRoots[pair].y = PairHeightOf(pair, root, rotation, _pairRoots[pair], pairs[pair], isGrounded, isReset, deltaTime, world, settings);
                _hips[pair] = _pairRoots[pair] + new float3(0f, pairs[pair].Body.HipHeight, 0f);
            }
        }

        private void UpdateHomes(quaternion rotation, LegPairLayout[] pairs, bool isGrounded, IWorld world, CharacterAnimationSettings settings)
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                int pair = PairOf(leg);
                CharacterProportions body = pairs[pair].Body;
                float3 supportRoot = SupportRootOf(pair, rotation);
                float3 home = HomePointOf(supportRoot, rotation, SideSignOf(leg) * body.StanceHalfWidth, body, isGrounded, world, settings);

                _homes[leg] = Constrain(leg, home, body);
            }
        }

        /// <remarks>
        /// Первый шаг запретом частоты не задерживается: задержанный, он копил отход вдвое больше обычного, и обе
        /// ноги уходили в перенос разом — подскок на старте.
        /// </remarks>
        private void ResetPlacement(float3 root, float bodyYaw)
        {
            _isInitialized = true;
            _wasAirborne = false;
            _ledgeLeg = NO_LEG;
            _gaitIndex = 0;
            _steadyTurn.Reset();

            for (int leg = 0; leg < LegCount; leg++)
            {
                FootMotion.Plant(ref _feet[leg], _homes[leg], bodyYaw);
                _feet[leg].SinceStep = INITIAL_REST_SECONDS;
                _feet[leg].Pitch = 0f;
            }

            _isStoppingRecovery = false;

            ResetStepSequence();
            Remember(root, bodyYaw);
        }

        /// <remarks>В воздухе стопы поджимаются под таз сглаженно: на выпрямленных ногах прыжок выглядит висением.</remarks>
        private void UpdateAirborne(quaternion rotation, float bodyYaw, LegPairLayout[] pairs, float deltaTime, CharacterAnimationSettings settings)
        {
            _wasAirborne = true;
            _isStoppingRecovery = false;

            for (int leg = 0; leg < LegCount; leg++)
            {
                CharacterProportions body = pairs[PairOf(leg)].Body;
                float3 airTarget = AirTargetOf(_hips[PairOf(leg)], rotation, SideSignOf(leg) * body.StanceHalfWidth, body, settings);

                FootMotion.Chase(ref _feet[leg], airTarget, bodyYaw, deltaTime, settings.Legs.ChaseTimeConstant);
            }

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.ApplyPitch(ref _feet[leg], deltaTime, settings);

            ApplyConstraints(pairs, settings);
        }

        private void UpdateGrounded(in StepFrame frame, in GroundedMotion motion)
        {
            CharacterAnimationSettings settings = frame.Settings;
            float stoppingSpeed = settings.Legs.MinStepLength * settings.Legs.MinStepsPerSecond;
            bool isMoving = motion.BodySpeed > stoppingSpeed;
            bool wasMoving = motion.PreviousBodySpeed > stoppingSpeed;
            bool justStopped = _wasAirborne == false && isMoving == false && wasMoving;

            LandIfWasAirborne(frame, motion.Velocity);
            UpdateLandingTargets(frame);
            ChaseHoppingPairs(frame, motion.DeltaTime);

            if (isMoving)
                _isStoppingRecovery = false;

            bool ownsStoppingRecovery = isMoving == false
                && UpdateStoppingRecovery(justStopped, motion.PreviousBodySpeed, frame.BodyYaw, motion.TimingBody, frame.SwingShare, settings);

            if (ownsStoppingRecovery == false)
                RefreshStepTargets(frame, motion.DeltaTime);

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.Advance(ref _feet[leg], motion.DeltaTime);

            AdvanceGaitPhase(motion.GaitPeriod, motion.DeltaTime);

            if (ownsStoppingRecovery == false)
                TryStartScheduledSteps(frame, motion.Velocity, motion.GaitPeriod, motion.DeltaTime);

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.Render(ref _feet[leg]);

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.ApplyPitch(ref _feet[leg], motion.DeltaTime, settings);

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.SettleOnGround(ref _feet[leg], _pairRoots[PairOf(leg)], IS_GROUNDED_TARGET, motion.DeltaTime, frame.Pairs[PairOf(leg)].Body, frame.World, settings);

            ApplyConstraints(frame.Pairs, frame.Settings);
        }

        /// <remarks>
        /// Стопы доезжают до земли переносом, и режим воздуха снимается сразу: по близости к дому он не снимался
        /// на бегу никогда. Новый цикл начинает нога по направлению движения, дальше ноги чередуются общей фазой.
        /// </remarks>
        private void LandIfWasAirborne(in StepFrame frame, float3 velocity)
        {
            if (_wasAirborne == false)
                return;

            _wasAirborne = false;
            _isStoppingRecovery = false;

            for (int leg = 0; leg < LegCount; leg++)
                FootMotion.StartLanding(ref _feet[leg], _homes[leg], frame.BodyYaw, frame.SwingSeconds);

            BeginStepSequence(LeadingLegOf(velocity, frame.Rotation));
        }

        /// <remarks>Цель приземления — каждый кадр: захваченная раз, она бралась от ещё не осевшего сглаженного корня.</remarks>
        private void UpdateLandingTargets(in StepFrame frame)
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_pairLandings[PairOf(leg)])
                    FootMotion.StartLanding(ref _feet[leg], _homes[leg], frame.BodyYaw, frame.SwingSeconds);

                if (_feet[leg].IsLanding)
                    _feet[leg].SwingTo = _homes[leg];
            }
        }

        private void ChaseHoppingPairs(in StepFrame frame, float deltaTime)
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_pairHops[PairOf(leg)] == false)
                    continue;

                float3 hopTarget = HopTargetOf(leg, frame.Rotation, frame.Pairs[PairOf(leg)].Body, frame.World, frame.Settings);
                FootMotion.Chase(ref _feet[leg], hopTarget, frame.BodyYaw, deltaTime, frame.Settings.Legs.HopChaseTimeConstant);
            }
        }

        private void RefreshStepTargets(in StepFrame frame, float deltaTime)
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                int pair = PairOf(leg);

                UpdateStepTargetConstraints(leg, frame, deltaTime);

                bool isSwinging = _feet[leg].Mode == FootMode.Stepping && _feet[leg].IsLanding == false;

                if (isSwinging)
                    KeepPawOrder(leg, frame.Rotation, frame.Pairs);
            }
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

        /// <summary>Сторона ноги знаком: минус у левой, плюс у правой.</summary>
        private static float SideSignOf(int leg)
        {
            return leg % LEGS_PER_PAIR == LEFT ? LEFT_SIDE : RIGHT_SIDE;
        }

        /// <summary>Точка под поясом: корень, сдвинутый вдоль курса.</summary>
        /// <remarks>Нулевое смещение — корень без операций: поворот нулевого вектора даёт минус ноль, а двуногий обязан шагать побитово как раньше.</remarks>
        private static float3 PairRootOf(float3 root, quaternion rotation, float forwardOffset)
        {
            if (forwardOffset == 0f)
                return root;

            return root + math.mul(rotation, new float3(0f, 0f, forwardOffset));
        }

        /// <summary>Высота опоры под поясом: у пояса над корнем — сам корень, у вынесенного — своя, сглаженная.</summary>
        /// <remarks>
        /// Вынесенный пояс въезжает на уступ раньше корня и щупает опору сам. Висит — если его участок тела держится
        /// за опору выше, чем под самим поясом, — тогда ищет опору рядом, а не найдя, запрыгивает.
        /// </remarks>
        private float PairHeightOf(
            int pair,
            float3 root,
            quaternion rotation,
            float3 pairRoot,
            in LegPairLayout layout,
            bool isGrounded,
            bool isReset,
            float deltaTime,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            _pairLandings[pair] = false;

            if (layout.ForwardOffset == 0f)
                return pairRoot.y;

            LegAnimationSettings legs = settings.Legs;
            float desired = pairRoot.y;
            float local = pairRoot.y;

            if (isGrounded)
            {
                desired = PairGroundProbe.SegmentGroundOf(root, rotation, layout, world, settings, pairRoot.y);

                if (FootStepper.TryFindStandableGround(world, pairRoot, legs.GirdleProbeUp, legs.GroundProbeDown, out float ground))
                    local = ground;
            }

            bool isHanging = math.abs(local - desired) > legs.GirdleHopHeight;

            _supportShifts[pair] = NO_SHIFT;

            if (isHanging && PairGroundProbe.TryFindSupportShift(root, rotation, layout, desired, world, settings, out float shift))
            {
                _supportShifts[pair] = shift;
                isHanging = false;
            }

            UpdatePairHop(pair, desired, isHanging, isGrounded, isReset, legs);

            // Прыгающий пояс не опускается ниже опоры под своими стопами: на спуске он садился раньше, чем стопы
            // сходили с уступа, и правило «ниже сустава» вдавливало их в край блока.
            float target = _pairHops[pair]
                ? math.max(desired, HighestGroundUnderFeet(pair, pairRoot.y + layout.Body.HipHeight, layout.Body, world, settings))
                : desired;

            _pairHeights[pair] = isReset
                ? desired
                : FootStepper.SmoothedScalar(_pairHeights[pair], target, deltaTime, legs.GirdleHeightTimeConstant);

            bool hasLanded = _pairHops[pair]
                && isHanging == false
                && math.abs(desired - _pairHeights[pair]) < HOP_LANDING_HEIGHT
                && AreFeetAboveTheirHomes(pair);

            if (hasLanded)
            {
                _pairHops[pair] = false;
                _pairLandings[pair] = true;
            }

            return _pairHeights[pair];
        }

        private void UpdatePairHop(int pair, float desired, bool isHanging, bool isGrounded, bool isReset, LegAnimationSettings legs)
        {
            if (isReset || isGrounded == false)
            {
                _pairHops[pair] = false;

                return;
            }

            bool shouldHop = _pairHops[pair] == false
                && (isHanging || math.abs(desired - _pairHeights[pair]) > legs.GirdleHopHeight);

            if (shouldHop)
                _pairHops[pair] = true;
        }

        /// <summary>Куда тянется стопа прыгающего пояса: под сустав, поджатой, но не срезая угол блока.</summary>
        /// <remarks>На подъёме — «сначала вверх, потом вперёд», на спуске — «сначала за край, потом вниз».</remarks>
        private float3 HopTargetOf(int leg, quaternion rotation, in CharacterProportions body, IWorld world, CharacterAnimationSettings settings)
        {
            float3 hip = _hips[PairOf(leg)];
            float3 air = AirTargetOf(hip, rotation, SideSignOf(leg) * body.StanceHalfWidth, body, settings);
            float3 current = _feet[leg].Rendered;
            float probeDown = body.HipHeight + settings.Legs.GroundProbeDown;
            float targetGround = PairGroundProbe.GroundBelow(world, new float3(air.x, hip.y, air.z), probeDown, air.y) + body.AnkleHeight;
            float currentGround = PairGroundProbe.GroundBelow(world, new float3(current.x, hip.y, current.z), probeDown, current.y) + body.AnkleHeight;

            if (current.y < targetGround - HOP_SETTLED_HEIGHT)
                return new float3(current.x, math.max(air.y, targetGround), current.z);

            return new float3(air.x, math.max(air.y, currentGround), air.z);
        }

        /// <summary>Точка, от которой считаются дома стоп пары: пояс, сдвинутый к найденной опоре.</summary>
        private float3 SupportRootOf(int pair, quaternion rotation)
        {
            float shift = _supportShifts[pair];

            if (shift == NO_SHIFT)
                return _pairRoots[pair];

            return _pairRoots[pair] + math.mul(rotation, new float3(0f, 0f, shift));
        }

        private float HighestGroundUnderFeet(int pair, float probeFrom, in CharacterProportions body, IWorld world, CharacterAnimationSettings settings)
        {
            float probeDown = body.HipHeight + settings.Legs.GroundProbeDown;
            float highest = float.MinValue;

            for (int leg = FirstLegOf(pair); leg < FirstLegOf(pair + 1); leg++)
            {
                float3 foot = _feet[leg].Rendered;

                if (FootStepper.TryFindGround(world, new float3(foot.x, probeFrom, foot.z), 0f, probeDown, out float ground))
                    highest = math.max(highest, ground);
            }

            return highest;
        }

        /// <summary>Поднялись ли стопы пояса над уровнем, на который им садиться: иначе посадка срежет угол ступени.</summary>
        /// <remarks>Дом — прошлого кадра: этот ещё не посчитан, а за кадр он сдвигается на сантиметры.</remarks>
        private bool AreFeetAboveTheirHomes(int pair)
        {
            for (int leg = FirstLegOf(pair); leg < FirstLegOf(pair + 1); leg++)
            {
                if (_feet[leg].Rendered.y < _homes[leg].y - HOP_SETTLED_HEIGHT)
                    return false;
            }

            return true;
        }

        private static int FirstLegOf(int pair)
        {
            return pair * LEGS_PER_PAIR;
        }

        /// <summary>Пояс, который задаёт темп: с самыми короткими ногами — длинной и медленный темп хватит.</summary>
        private static int TimingPairOf(LegPairLayout[] pairs)
        {
            int shortest = FIRST_PAIR;

            for (int pair = 1; pair < pairs.Length; pair++)
            {
                if (pairs[pair].Body.LegReach < pairs[shortest].Body.LegReach)
                    shortest = pair;
            }

            return shortest;
        }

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

        /// <summary>Можно ли упёршейся ноге пробить потолок ног в воздухе: пока пояс прыгает или садится, и на старте.</summary>
        /// <remarks>Старт быстрой походки — прыжок с места: задняя пара, ждущая переднюю, успевает упереться в длину ног.</remarks>
        private bool IsPastTheAirLimitAllowed()
        {
            return _isStartingUp || IsAnyPairHoppingOrLanding();
        }

        /// <summary>Прыгает ли какой-то пояс или садятся ли после прыжка его стопы: посадка — часть прыжка.</summary>
        private bool IsAnyPairHoppingOrLanding()
        {
            for (int pair = 0; pair < PairCount; pair++)
            {
                if (_pairHops[pair])
                    return true;
            }

            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_feet[leg].IsLanding && _feet[leg].Mode == FootMode.Stepping)
                    return true;
            }

            return false;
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

        /// <summary>Выбирает походку по скорости и переводит очередь на её фазы, не начиная цикл заново.</summary>
        /// <remarks>Прошлый отрыв забывается: его фаза — старой походки, мерить от неё значит мерить чужой линейкой.</remarks>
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

        /// <summary>Дом стопы: точка под поясом, отведённая на полуширину стойки и посаженная на опору.</summary>
        private static float3 HomePointOf(
            float3 root,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            bool isGrounded,
            IWorld world,
            CharacterAnimationSettings settings
        )
        {
            float3 home = root + math.mul(rotation, new float3(sideOffset, 0f, 0f));
            home.y = FootStepper.SupportedGroundOf(world, root, home, isGrounded, settings) + body.AnkleHeight;

            return home;
        }

        /// <summary>Желаемая точка стопы в воздухе: под тазом, поджатая на долю рабочей длины ноги.</summary>
        /// <remarks>От таза, а не от дома: дом в полёте у самых ступней, и стопа задиралась выше таза.</remarks>
        private static float3 AirTargetOf(
            float3 hip,
            quaternion rotation,
            float sideOffset,
            in CharacterProportions body,
            CharacterAnimationSettings settings
        )
        {
            float3 target = hip + math.mul(rotation, new float3(sideOffset, 0f, 0f));

            // От рабочей длины в покое, а не от предельного вылета: иначе стопа уходила ниже собственных ступней.
            target.y = hip.y - body.LegDrop * settings.Legs.AirTuckShare;

            return target;
        }

        /// <summary>Загоняет точку в достижимое от сустава пояса множество.</summary>
        private float3 Constrain(int leg, float3 point, in CharacterProportions body)
        {
            return FootStepper.ConstrainedToJoint(
                point,
                _hips[PairOf(leg)],
                _rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );
        }

        /// <summary>Длина ноги для отрисовки стопы в этом кадре.</summary>
        /// <remarks>
        /// Видимых бедра и голени нет, поэтому ногу можно тянуть дальше кости (правило пользователя от 2026-10-04):
        /// стопа, оставшаяся на опоре ниже тела, держит опору, а стопа в переносе на уступ тянется к нему.
        /// В обычной ходьбе стопы на уровне тела, и предел — обычная длина ноги.
        /// </remarks>
        private float ReachOf(int leg, in CharacterProportions body, CharacterAnimationSettings settings)
        {
            FootState foot = _feet[leg];
            bool isReachingForLedge = foot.Mode == FootMode.Stepping && foot.IsOverLedge;
            float bodyGround = _pairRoots[PairOf(leg)].y;
            bool isPlanted = foot.Mode == FootMode.Planted;
            bool isLeftBelow = isPlanted && foot.Position.y - body.AnkleHeight < bodyGround - settings.Legs.MaxFootRise;
            bool isHoldingDuringStepUp = isPlanted && _ledgeLeg != NO_LEG;
            bool isStretched = isReachingForLedge || isLeftBelow || isHoldingDuringStepUp;

            return isStretched ? StretchedReachOf(body, settings) : body.LegReach;
        }

        /// <summary>Накладывает ограничения ноги на отрисовку этого кадра.</summary>
        /// <remarks>Только на отрисовку: подтяжка точки постановки копилась бы, и опорная нога ехала бы и у стоящего.</remarks>
        private void ApplyConstraints(LegPairLayout[] pairs, CharacterAnimationSettings settings)
        {
            for (int leg = 0; leg < LegCount; leg++)
            {
                CharacterProportions body = pairs[PairOf(leg)].Body;

                _feet[leg].Rendered = FootStepper.ConstrainedToJoint(
                    _feet[leg].Rendered,
                    _hips[PairOf(leg)],
                    _rotation,
                    ReachOf(leg, body, settings),
                    body.FootClearance,
                    body.StanceHalfWidth
                );
            }

            for (int pair = 0; pair < PairCount; pair++)
                SeparateFeet(pair, pairs[pair].Body);

            for (int pair = 1; pair < PairCount; pair++)
            {
                SeparateAlongBody(FirstLegOf(pair) + LEFT, pairs[pair].Body);
                SeparateAlongBody(FirstLegOf(pair) + RIGHT, pairs[pair].Body);
            }
        }

        /// <summary>Страховка «задняя лапа не впереди передней своей стороны» для отрисовки.</summary>
        /// <remarks>Опорную лапу не двигает: весь сдвиг берёт переносимая. Обе стоят — порядок вернёт следующий шаг.</remarks>
        private void SeparateAlongBody(int hindLeg, in CharacterProportions body)
        {
            int frontLeg = hindLeg - LEGS_PER_PAIR;
            ref FootState front = ref _feet[frontLeg];
            ref FootState hind = ref _feet[hindLeg];
            bool areBothPlanted = front.Mode == FootMode.Planted && hind.Mode == FootMode.Planted;

            if (areBothPlanted)
                return;

            float3 forward = math.mul(_rotation, math.forward());
            float gap = math.dot(front.Rendered - hind.Rendered, forward);
            float shortage = body.MinFootSeparation - gap;

            if (shortage <= 0f)
                return;

            float frontShare = ShareOfSeparation(front, hind);

            front.Rendered += forward * (shortage * frontShare);
            hind.Rendered -= forward * (shortage * (MOVES_ALONE - frontShare));
        }

        /// <summary>Держит цель шага лапы в порядке вдоль тела: задняя не впереди передней и не ближе разведения.</summary>
        /// <remarks>
        /// Правило пользователя от 2026-09-26. Сравнивается с тем, где соседняя лапа будет стоять, и только вдоль
        /// курса. Зажата с двух сторон — побеждает запрет задней лапе обгонять переднюю.
        /// </remarks>
        private void KeepPawOrder(int leg, quaternion rotation, LegPairLayout[] pairs)
        {
            if (PairCount < 2)
                return;

            int pair = PairOf(leg);
            float gap = pairs[pair].Body.MinFootSeparation;
            float3 forward = math.mul(rotation, math.forward());
            ref FootState foot = ref _feet[leg];
            float along = math.dot(foot.SwingTo, forward);

            if (pair + 1 < PairCount)
            {
                float hindAlong = math.dot(PlannedPointOf(leg + LEGS_PER_PAIR), forward);
                along = math.max(along, hindAlong + gap);
            }

            if (pair > 0)
            {
                float frontAlong = math.dot(PlannedPointOf(leg - LEGS_PER_PAIR), forward);
                along = math.min(along, frontAlong - gap);
            }

            foot.SwingTo += forward * (along - math.dot(foot.SwingTo, forward));
        }

        /// <summary>Где лапа будет стоять: цель переноса, если она в воздухе, иначе её точка.</summary>
        private float3 PlannedPointOf(int leg)
        {
            return _feet[leg].Mode == FootMode.Stepping ? _feet[leg].SwingTo : _feet[leg].Position;
        }

        /// <summary>Отрывает вместе с ногой все опорные ноги той же фазы — пару в быстрой походке, диагональ в рыси.</summary>
        /// <remarks>
        /// Отрываясь поодиночке, группа после смены походки на развороте не собиралась: 69% кадров с разорванными
        /// парами. У двуногого групп нет — фазы разные.
        /// </remarks>
        private void LiftPhaseGroup(int leg, in StepFrame frame)
        {
            for (int mate = 0; mate < LegCount; mate++)
            {
                if (mate == leg || PhaseOf(mate) != PhaseOf(leg))
                    continue;

                if (_feet[mate].Mode != FootMode.Planted || _pairHops[PairOf(mate)])
                    continue;

                if (TryStartStep(mate, FULL_DRIFT, FORCED, frame) == false)
                    continue;

                _isSteppedOutOfTurn[mate] = true;
                KeepPawOrder(mate, frame.Rotation, frame.Pairs);
            }
        }

        /// <summary>Разводит стопы пары, если они всё-таки сошлись ближе допустимого.</summary>
        /// <remarks>
        /// Страховка последней инстанции, только для отрисовки. Опорную стопу не двигает — её сдвиг и есть
        /// проскальзывание; всю поправку берёт переносимая. При боковом и диагональном движении порядок по
        /// локальной X не навязывается: там стопы разводятся поперёк траектории.
        /// </remarks>
        private void SeparateFeet(int pair, in CharacterProportions body)
        {
            ref FootState left = ref _feet[FirstLegOf(pair) + LEFT];
            ref FootState right = ref _feet[FirstLegOf(pair) + RIGHT];
            float3 hip = _hips[pair];
            quaternion inverse = math.inverse(_rotation);
            float3 localLeft = math.mul(inverse, left.Rendered - hip);
            float3 localRight = math.mul(inverse, right.Rendered - hip);
            bool hasLateralMovement = FootStepper.IsSidewaysMovement(_bodyVelocity, _rotation)
                || FootStepper.IsDiagonalMovement(_bodyVelocity, _rotation);
            float leftShare = ShareOfSeparation(left, right);
            float rightShare = MOVES_ALONE - leftShare;

            // Обе стоят — порядок сдвигом не восстанавливается: его чинит шаг по углу разворота.
            bool areBothPlanted = left.Mode == FootMode.Planted && right.Mode == FootMode.Planted;
            bool areCrossed = hasLateralMovement == false && areBothPlanted == false && localLeft.x >= localRight.x;

            if (areCrossed)
            {
                // Разводим в текущих осях корпуса: вдоль мировой линии продольный разнос маскировал заступ.
                float center = localLeft.x * rightShare + localRight.x * leftShare;

                localLeft.x = center - body.MinFootSeparation * leftShare;
                localRight.x = center + body.MinFootSeparation * rightShare;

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

        /// <summary>Какую долю разведения берёт левая стопа: ноль — она стоит, единица — стоит правая, поровну — обе в одном состоянии.</summary>
        private static float ShareOfSeparation(in FootState left, in FootState right)
        {
            bool isLeftPlanted = left.Mode == FootMode.Planted;
            bool isRightPlanted = right.Mode == FootMode.Planted;

            if (isLeftPlanted == isRightPlanted)
                return EVEN_SHARE;

            return isLeftPlanted ? STANDS_STILL : MOVES_ALONE;
        }

        /// <summary>Последовательно возвращает стопы под остановившееся тело, сохраняя опору у каждой пары.</summary>
        /// <remarks>
        /// Обычная фаза на нулевой скорости медленная и держала стопы в беговой позе полсекунды. Переносимая стопа
        /// сразу разворачивается домой, дальше возвращается самая далёкая, по одной за раз.
        /// </remarks>
        private bool UpdateStoppingRecovery(
            bool justStopped,
            float previousBodySpeed,
            float bodyYaw,
            in CharacterProportions timingBody,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            if (justStopped)
                BeginStoppingRecovery(previousBodySpeed, bodyYaw, timingBody, swingShare, settings);

            if (_isStoppingRecovery == false)
                return false;

            if (CountStepping() > 0)
                return true;

            int farthest = FarthestFromHome(out float farthestDrift);

            if (farthestDrift <= RETURNED_HOME_DRIFT)
            {
                _isStoppingRecovery = false;
                ResetStepSequence();

                return false;
            }

            FootMotion.StartReturnStep(ref _feet[farthest], _homes[farthest], bodyYaw, _stoppingSwingSeconds, settings);

            return true;
        }

        private void BeginStoppingRecovery(
            float previousBodySpeed,
            float bodyYaw,
            in CharacterProportions timingBody,
            float swingShare,
            CharacterAnimationSettings settings
        )
        {
            _isStoppingRecovery = true;
            _stoppingSwingSeconds = FootStepper.SwingSecondsOf(previousBodySpeed, timingBody, swingShare, settings);
            ResetStepSequence();

            for (int leg = 0; leg < LegCount; leg++)
            {
                bool turnsHome = _feet[leg].Mode == FootMode.Stepping && _feet[PartnerOf(leg)].Mode == FootMode.Planted;

                if (turnsHome)
                    FootMotion.StartReturnStep(ref _feet[leg], _homes[leg], bodyYaw, _stoppingSwingSeconds, settings);
            }
        }

        /// <remarks>Стопы прыгающего пояса висят в воздухе: вернуть их домой переносом — сорвать прыжок.</remarks>
        private int FarthestFromHome(out float farthestDrift)
        {
            int farthest = 0;
            farthestDrift = _pairHops[PairOf(0)] ? 0f : math.distance(_feet[0].Position, _homes[0]);

            for (int leg = 1; leg < LegCount; leg++)
            {
                if (_pairHops[PairOf(leg)])
                    continue;

                float drift = math.distance(_feet[leg].Position, _homes[leg]);

                if (drift > farthestDrift)
                {
                    farthest = leg;
                    farthestDrift = drift;
                }
            }

            return farthest;
        }

        /// <summary>Запускает стопы, назначенные общей фазой, — по одной, пока очередь пропускает.</summary>
        /// <remarks>Ноги одной фазы обязаны оторваться в одном кадре. У двуногого за отрывом всегда полупериод ожидания.</remarks>
        private void TryStartScheduledSteps(in StepFrame frame, float3 velocity, float gaitPeriod, float deltaTime)
        {
            if (_hasStepSequence == false)
                BeginStartup(LeadingLegOf(velocity, frame.Rotation));

            TryStartStretchedStep(frame);

            for (int attempt = 0; attempt < LegCount; attempt++)
            {
                if (TryStartScheduledStep(frame, velocity, gaitPeriod, deltaTime) == false)
                    return;
            }
        }

        /// <summary>Пытается запустить ровно одну стопу, назначенную общей фазой.</summary>
        /// <remarks>Расстояние и угол только говорят, что назначенной ноге пора; очередь и интервал — у общей фазы.</remarks>
        private bool TryStartScheduledStep(in StepFrame frame, float3 velocity, float gaitPeriod, float deltaTime)
        {
            if (TrySkipHoppingLegs() == false)
                return false;

            // Шагнувшая вне очереди нога свою очередь пропускает: ждать, пока отстанет снова, — держать всю очередь.
            if (_isSteppedOutOfTurn[_nextLeg])
            {
                _isSteppedOutOfTurn[_nextLeg] = false;
                PassTurn(_nextLeg);

                return true;
            }

            GiveTurnToPartnerOnDiagonal(frame, velocity);

            // Очередная нога уже упёрлась в длину — ждать фазы ей незачем. Двуногого не касается: принято глазами.
            bool isNextPlanted = _feet[_nextLeg].Mode != FootMode.Stepping;
            bool isUrgent = PairCount > 1 && isNextPlanted && IsOutOfReach(_nextLeg, frame.Pairs[PairOf(_nextLeg)].Body);

            // Упёршаяся вбок ждать фазы тоже не обязана, но потолок ног в воздухе не пробивает: на развороте
            // так упирается почти каждая лапа, и с пробоем в воздух уходили все четыре.
            bool isCramped = isNextPlanted && IsPastSidewaysRoom(_nextLeg, frame.Pairs);
            float phaseGate = math.max(GapToNextLift() - deltaTime / math.max(gaitPeriod, math.EPSILON), 0f);
            bool isGateOpenEarly = isUrgent || isCramped || _isStartingUp;
            bool isGateClosed = isGateOpenEarly == false && _stepPhaseProgress + PHASE_GATE_TOLERANCE < phaseGate;

            if (isGateClosed)
                return false;

            // Упёршаяся нога пробивает потолок ног в воздухе: скольжение опорной лапы пользователь забраковал.
            bool isAirFull = CountStepping() >= MaxLegsInAir() && isUrgent == false;

            if (isAirFull)
                return false;

            int leg = _nextLeg;

            if (TryStartStep(leg, StartupDriftShareOf(leg), NOT_FORCED, frame) == false)
                return false;

            if (_isStartingUp && ++_startupLifts >= LegCount)
                _isStartingUp = false;

            KeepPawOrder(leg, frame.Rotation, frame.Pairs);
            LiftPhaseGroup(leg, frame);

            _gaitPhase = PhaseOf(leg);
            _stepPhaseProgress = 0f;
            PassTurn(leg);

            return true;
        }

        /// <summary>На диагонали очередь отдаётся соседке, если та уже упёрлась в длину, а очередная — нет.</summary>
        private void GiveTurnToPartnerOnDiagonal(in StepFrame frame, float3 velocity)
        {
            int partner = PartnerOf(_nextLeg);
            CharacterProportions nextBody = frame.Pairs[PairOf(_nextLeg)].Body;
            bool nextMustRecoverReach = _feet[_nextLeg].Mode != FootMode.Stepping && IsOutOfReach(_nextLeg, nextBody);
            bool partnerMustRecoverReach = _feet[partner].Mode != FootMode.Stepping && IsOutOfReach(partner, nextBody);
            bool shouldSwap = FootStepper.IsDiagonalMovement(velocity, frame.Rotation)
                && nextMustRecoverReach == false
                && partnerMustRecoverReach;

            if (shouldSwap)
                _nextLeg = partner;
        }

        private void PassTurn(int leg)
        {
            _lastLeg = leg;
            _lastLiftPhase = PhaseOf(leg);
            _nextLeg = NextInCycle(leg);
        }

        /// <summary>Скорость точки пояса: у пояса над корнем — тела, у вынесенного — своя по смещению.</summary>
        /// <remarks>На повороте передний пояс уходит вбок на плече в полметра, и шаг по скорости центра этого не видел.</remarks>
        private float3 PairVelocityOf(int pair, in LegPairLayout layout, float3 bodyVelocity, float deltaTime)
        {
            if (layout.ForwardOffset == 0f || deltaTime <= 0f)
                return bodyVelocity;

            float3 shift = _pairRoots[pair] - _previousPairRoots[pair];

            return new float3(shift.x / deltaTime, bodyVelocity.y, shift.z / deltaTime);
        }

        /// <summary>Даёт шагнуть вне очереди ноге, которую уже тянет пределом длины.</summary>
        /// <remarks>
        /// У четвероногого нога ждёт фазы до трёх четвертей периода и упирается раньше. Очередь не сдвигается —
        /// её место потом пропускается. У одного пояса не срабатывает: двуногий шагает как до обобщения.
        /// </remarks>
        private void TryStartStretchedStep(in StepFrame frame)
        {
            bool isAirFull = CountStepping() >= MaxLegsInAir() && IsPastTheAirLimitAllowed() == false;

            if (isAirFull)
                return;

            int leg = PairCount == 1 ? NO_LEG : StretchedLegOf(frame.Pairs);

            // Упёрлась сама очередная — её отпустит очередь; шагни другая, заняла бы потолок.
            if (leg == NO_LEG || leg == _nextLeg)
                return;

            if (TryStartStep(leg, FULL_DRIFT, NOT_FORCED, frame) == false)
                return;

            _isSteppedOutOfTurn[leg] = true;
            KeepPawOrder(leg, frame.Rotation, frame.Pairs);
        }

        /// <summary>Первая по циклу опорная нога, которую уже тянет пределом длины. Нет такой — <see cref="NO_LEG"/>.</summary>
        private int StretchedLegOf(LegPairLayout[] pairs)
        {
            int stretched = NO_LEG;

            for (int leg = 0; leg < LegCount; leg++)
            {
                if (_feet[leg].Mode != FootMode.Planted || _pairHops[PairOf(leg)])
                    continue;

                if (IsOutOfRoom(leg, pairs) == false)
                    continue;

                if (stretched == NO_LEG || IsEarlierInCycle(leg, stretched))
                    stretched = leg;
            }

            return stretched;
        }

        /// <summary>Передаёт очередь мимо ног прыгающего пояса. Ложь — прыгают все, шагать некому.</summary>
        private bool TrySkipHoppingLegs()
        {
            for (int attempt = 0; attempt < LegCount; attempt++)
            {
                if (_pairHops[PairOf(_nextLeg)] == false)
                    return true;

                _nextLeg = NextInCycle(_nextLeg);
            }

            return false;
        }

        /// <summary>Какую долю периода фаза обязана пройти от прошлого отрыва до следующего.</summary>
        /// <remarks>Та же нога второй раз подряд (очередь отдана соседке) ждёт наименьший интервал, а не цикл.</remarks>
        private float GapToNextLift()
        {
            if (_lastLeg == NO_LEG)
                return 0f;

            if (_nextLeg == _lastLeg)
                return SmallestGap();

            return Fraction(PhaseOf(_nextLeg) - _lastLiftPhase);
        }

        private float SmallestGap()
        {
            float smallest = FULL_PHASE;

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

        private int LegAfterPhase(float phase)
        {
            int next = NO_LEG;

            for (int candidate = 0; candidate < LegCount; candidate++)
            {
                bool isAfter = PhaseOf(candidate) > phase;

                if (isAfter && (next == NO_LEG || IsEarlierInCycle(candidate, next)))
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

        /// <summary>Пересчитывает ограничения цели переноса в осях ожидаемого приземления.</summary>
        /// <remarks>
        /// За перенос корпус уедет и довернёт: обрезать цель от текущего таза значит съесть упреждение уже на
        /// следующем кадре. Боковому и быстрому диагональному шагу граница по соседке не нужна — у них своя раскладка.
        /// Пояс, вынесенный от корня, считается в позе, довёрнутой к приземлению (<see cref="TurningStepTargetOf"/>).
        /// </remarks>
        private void UpdateStepTargetConstraints(int leg, in StepFrame frame, float deltaTime)
        {
            ref FootState foot = ref _feet[leg];

            // Переносу на уступ цель задана верхом уступа: от будущего таза её срезало бы обратно к кромке.
            if (foot.Mode != FootMode.Stepping || foot.IsLanding || foot.IsOverLedge)
                return;

            int pair = PairOf(leg);
            CharacterProportions body = frame.Pairs[pair].Body;
            float swingShare = frame.SwingShare;
            CharacterAnimationSettings settings = frame.Settings;
            float remainingSwing = math.max(foot.SwingSeconds * (FULL_PHASE - foot.Phase) - deltaTime, 0f);
            bool isCarriedByTurn = IsCarriedByTurn(frame.Pairs[pair]);
            quaternion turn = TurnOver(remainingSwing, frame);
            quaternion rotation = isCarriedByTurn ? math.mul(turn, frame.Rotation) : frame.Rotation;
            float3 velocity = isCarriedByTurn ? ChordVelocityOver(remainingSwing, frame) : _pairVelocities[pair];
            float3 pairRoot = isCarriedByTurn ? TurnedAroundRoot(_pairRoots[pair], turn) : _pairRoots[pair];
            float3 horizontal = new float3(velocity.x, 0f, velocity.z);
            float3 futureRoot = pairRoot + horizontal * remainingSwing;
            float3 futureHip = futureRoot + new float3(0f, body.HipHeight, 0f);
            StepLayout layout = StepLayout.Of(velocity, rotation, body, swingShare, settings);

            if (isCarriedByTurn)
                layout = layout.WithoutDiagonalSplit();

            if (layout.KeepsBesidePartner)
            {
                float3 partnerPlace = isCarriedByTurn
                    ? TurnedAroundRoot(_homes[PartnerOf(leg)], turn)
                    : _feet[PartnerOf(leg)].Position;

                foot.SwingTo = FootStepper.ClampedBesideOther(
                    foot.SwingTo,
                    partnerPlace,
                    futureRoot,
                    rotation,
                    SideSignOf(leg),
                    body
                );
            }

            foot.SwingTo = FootStepper.ConstrainedToJoint(
                foot.SwingTo,
                futureHip,
                rotation,
                body.LegReach,
                body.FootClearance,
                body.StanceHalfWidth
            );
        }

        /// <summary>Решает, пора ли ноге шагнуть, и если да — заводит перенос.</summary>
        /// <remarks>
        /// Два триггера: стопа отошла от дома дальше порога или корпус развернулся дальше предела. Поверх — запрет
        /// шагать чаще предельной частоты. Вышедшая за длину ноги стопа шагает немедленно, мимо запрета и мимо
        /// соседки. Обе ноги пары в воздухе разом — фаза полёта, только когда шаг упёрся в анатомический предел.
        /// </remarks>
        private bool TryStartStep(int leg, float driftShare, bool isForced, in StepFrame frame)
        {
            ref FootState foot = ref _feet[leg];

            if (foot.Mode == FootMode.Stepping)
                return false;

            int pair = PairOf(leg);
            FootState partner = _feet[PartnerOf(leg)];
            bool isInStepWithPartner = IsInStepWithPartner(leg);
            float3 home = _homes[leg];
            float3 root = _pairRoots[pair];
            float3 velocity = _pairVelocities[pair];
            CharacterProportions body = frame.Pairs[pair].Body;
            CharacterAnimationSettings settings = frame.Settings;
            bool isOutOfReach = FootMotion.IsOutOfReach(foot, _hips[pair], frame.Rotation, body) || IsPastSidewaysRoom(leg, frame.Pairs);
            float shortestStepInterval = STEPS_PER_PERIOD / math.max(settings.Legs.MaxStepsPerSecond, math.EPSILON);
            bool isTooSoon = isForced == false && isOutOfReach == false && foot.SinceStep < shortestStepInterval;

            if (isTooSoon)
                return false;

            float drift = math.distance(foot.Position, home);
            float yawDrift = math.abs(FootStepper.WrappedAngle(frame.BodyYaw - foot.Yaw));
            float reach = FootStepper.StepReachOf(home, velocity, root, frame.Rotation, body);
            float speed = math.length(new float3(velocity.x, 0f, velocity.z));
            float halfStep = FootStepper.HalfStepLengthOf(speed, reach, body, frame.SwingShare, settings);
            bool hasDrifted = drift > halfStep * driftShare;
            bool hasTurned = yawDrift > math.radians(settings.Legs.MaxFootYawDrift);

            if (isForced == false && hasDrifted == false && hasTurned == false)
                return false;

            bool isOutrunningTheLegs = halfStep >= FootStepper.UsableStepReachOf(reach, settings) - math.EPSILON;
            bool isFarBehind = isOutrunningTheLegs && drift > halfStep * settings.Legs.FlightThresholdShare;
            bool waitsForPartner = isForced == false
                && partner.Mode == FootMode.Stepping
                && isInStepWithPartner == false
                && isFarBehind == false
                && isOutOfReach == false;

            if (waitsForPartner)
                return false;

            float3 target = IsCarriedByTurn(frame.Pairs[pair])
                ? TurningStepTargetOf(leg, home, body, frame)
                : FootStepper.StepTargetOf(
                    frame.World,
                    home,
                    velocity,
                    root,
                    frame.Rotation,
                    partner.Position,
                    SideSignOf(leg),
                    IS_GROUNDED_TARGET,
                    body,
                    frame.SwingSeconds,
                    halfStep,
                    StepLayout.Of(velocity, frame.Rotation, body, frame.SwingShare, settings),
                    settings
                );
            float targetYaw = FootMotion.PlantYawOf(frame.BodyYaw, frame.TurnRate, settings);

            // Цель на уступе выше обычного подъёма стопы: по прямой стопа прошла бы сквозь угол блока.
            bool isOntoLedge = target.y - foot.Rendered.y > settings.Legs.MaxFootRise;

            if (isOntoLedge)
                FootMotion.StartLedgeStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);
            else
                FootMotion.StartStep(ref foot, target, targetYaw, frame.SwingSeconds, settings);

            return true;
        }

        /// <summary>Возит ли разворот корпуса этот пояс по дуге: да у любого, вынесенного от корня.</summary>
        /// <remarks>Пояс над корнем разворот только крутит на месте — так шагает двуногий, и его путь не меняется.</remarks>
        private static bool IsCarriedByTurn(in LegPairLayout layout)
        {
            return layout.ForwardOffset != 0f;
        }

        /// <summary>Цель шага ноги вынесенного пояса: планируется в позе, которую корпус примет к середине опоры.</summary>
        /// <remarks>
        /// На развороте почти на месте скорость такого пояса — почти вся от поворота: передний едет по дуге вбок
        /// в одну сторону, задний в другую. Прочитанная как ходьба боком, она ставила лапы в боковую раскладку
        /// у бокового предела и продолжала дугу касательной — лапы уходили на 0.8 м от пояса при стойке 0.19.
        /// Поэтому раскладку здесь решает скорость самого тела, а поворот переносит дом и пояс вокруг корня.
        /// Разноса по диагонали у такого пояса нет: на пределе вылета у четвероногого обычная рысь, и разнос
        /// срабатывал бы на любой кривой, снимая границу по соседке.
        ///
        /// Граница «не заступать за соседку» — её дом в той же позе, а не её нынешнее место. Соседку, которая ещё
        /// стоит, поворот уводит под брюхо, и граница от её места выталкивала лапу к боковому пределу; оттуда её
        /// уводило ещё дальше, и за пару шагов все лапы пояса переползали на одну сторону.
        /// </remarks>
        private float3 TurningStepTargetOf(int leg, float3 home, in CharacterProportions body, in StepFrame frame)
        {
            float midStanceSeconds = frame.SwingSeconds + (frame.GaitPeriod - frame.SwingSeconds) * EVEN_SHARE;
            quaternion turn = TurnOver(midStanceSeconds, frame);
            float3 turnedHome = TurnedAroundRoot(home, turn);
            float3 turnedPartnerHome = TurnedAroundRoot(_homes[PartnerOf(leg)], turn);
            float3 turnedPairRoot = TurnedAroundRoot(_pairRoots[PairOf(leg)], turn);
            quaternion turnedRotation = math.mul(turn, frame.Rotation);
            float3 chordVelocity = ChordVelocityOver(midStanceSeconds, frame);
            float reach = FootStepper.StepReachOf(turnedHome, chordVelocity, turnedPairRoot, turnedRotation, body);
            float halfStep = BodyHalfStepOf(reach, body, frame);
            StepLayout layout = StepLayout.Of(chordVelocity, turnedRotation, body, frame.SwingShare, frame.Settings).WithoutDiagonalSplit();

            return FootStepper.StepTargetOf(
                frame.World,
                turnedHome,
                chordVelocity,
                turnedPairRoot,
                turnedRotation,
                turnedPartnerHome,
                SideSignOf(leg),
                IS_GROUNDED_TARGET,
                body,
                frame.SwingSeconds,
                halfStep,
                layout,
                frame.Settings
            );
        }

        /// <summary>Полушаг от поступи самого тела при темпе, который идёт сейчас.</summary>
        /// <remarks>
        /// Не от линейного периода по скорости тела: на развороте темп задаёт угловой период, в пять раз короче,
        /// и полушаг медленной ходьбы уносил цель на 0.3 м вперёд. На прямой оба периода совпадают.
        /// </remarks>
        private float BodyHalfStepOf(float reach, in CharacterProportions body, in StepFrame frame)
        {
            float speed = math.length(new float3(_bodyVelocity.x, 0f, _bodyVelocity.z));
            float usable = FootStepper.UsableStepReachOf(reach, frame.Settings);
            float stanceSeconds = math.max(frame.GaitPeriod - frame.SwingSeconds, 0f);
            float shortest = math.min(frame.Settings.Legs.MinStepLength, usable);

            return math.clamp(stanceSeconds * speed * EVEN_SHARE, shortest, usable);
        }

        /// <summary>Скорость тела, довёрнутая на половину поворота за заданное время: вдоль хорды дуги, а не касательной.</summary>
        /// <remarks>На круге в 6 м на 5 м/с касательная за четверть секунды уводила цель наружу поворота на 0.13 м.</remarks>
        private float3 ChordVelocityOver(float seconds, in StepFrame frame)
        {
            quaternion halfTurn = TurnOver(seconds * EVEN_SHARE, frame);

            return math.mul(halfTurn, _bodyVelocity);
        }

        /// <summary>Поворот корпуса за заданное время, если разворот, который держится, продолжится.</summary>
        /// <remarks>
        /// Не мгновенная скорость: поправка курса на два градуса — один кадр на 120°/с, и продлённая до середины
        /// опоры она ставила лапы под разворот на 36°, враскоряку. См. <see cref="SteadyTurnTracker"/>.
        /// </remarks>
        private static quaternion TurnOver(float seconds, in StepFrame frame)
        {
            return quaternion.RotateY(frame.SteadyTurnRate * seconds);
        }

        /// <summary>Точка, увезённая поворотом корпуса вокруг его корня.</summary>
        private float3 TurnedAroundRoot(float3 point, quaternion turn)
        {
            return _previousRoot + math.mul(turn, point - _previousRoot);
        }

        /// <summary>Упёрлась ли опорная нога: в длину ноги или, у вынесенного пояса, в боковой запас.</summary>
        private bool IsOutOfRoom(int leg, LegPairLayout[] pairs)
        {
            return IsOutOfReach(leg, pairs[PairOf(leg)].Body) || IsPastSidewaysRoom(leg, pairs);
        }

        /// <summary>Ушла ли опорная лапа вынесенного пояса дальше бокового предела наружу или под соседку внутрь.</summary>
        /// <remarks>
        /// На развороте вбок лапу уводит не только дуга пояса, но и поворот осей корпуса: стоящая впереди или позади
        /// пояса лапа уезжает вбок сама. Нога при этом ещё достаёт, и правило длины молчит, а на экране — шпагат.
        /// </remarks>
        private bool IsPastSidewaysRoom(int leg, LegPairLayout[] pairs)
        {
            int pair = PairOf(leg);

            if (IsCarriedByTurn(pairs[pair]) == false || _feet[leg].Mode != FootMode.Planted)
                return false;

            CharacterProportions body = pairs[pair].Body;
            float3 local = math.mul(math.inverse(_rotation), _feet[leg].Position - _pairRoots[pair]);
            float outward = local.x * SideSignOf(leg);
            bool isTooWide = outward > body.MaxFootSideways;
            bool isUnderPartner = outward < -body.MinFootSeparation * EVEN_SHARE;

            return isTooWide || isUnderPartner;
        }

        /// <summary>Вышла ли точка опоры ноги за достижимое от её пояса множество.</summary>
        private bool IsOutOfReach(int leg, in CharacterProportions body)
        {
            return FootMotion.IsOutOfReach(_feet[leg], _hips[PairOf(leg)], _rotation, body);
        }

        /// <summary>Прокручивает фазу походки по уже выбранному линейному или угловому периоду.</summary>
        private void AdvanceGaitPhase(float gaitPeriod, float deltaTime)
        {
            float phaseDelta = deltaTime / math.max(gaitPeriod, math.EPSILON);

            _gaitPhase += phaseDelta;
            _stepPhaseProgress = math.min(_stepPhaseProgress + phaseDelta, FULL_PHASE);

            if (_gaitPhase >= FULL_PHASE)
                _gaitPhase -= math.floor(_gaitPhase);
        }

        /// <summary>Начинает цикл с места: первый круг ноги отрываются раньше своей фазы и шагают короче.</summary>
        /// <remarks>
        /// Из покоя отстают все стопы разом, и ждущая своей фазы нога к очереди уже тянулась по земле —
        /// четвероногое трогалось секунду с лишним. Разгон ногами; двуногого не касается.
        /// </remarks>
        private void BeginStartup(int leadingLeg)
        {
            BeginStepSequence(leadingLeg);

            _isStartingUp = PairCount > 1;
            _startupLifts = 0;
            _startupPhase = PhaseOf(leadingLeg);
        }

        /// <summary>Какую долю полушага нога обязана отстать, чтобы оторваться.</summary>
        private float StartupDriftShareOf(int leg)
        {
            if (_isStartingUp == false)
                return FULL_DRIFT;

            return math.max(Fraction(PhaseOf(leg) - _startupPhase), STARTUP_MIN_DRIFT_SHARE);
        }

        /// <summary>Отрывается ли нога вместе с соседкой по поясу: у походки у них одна фаза.</summary>
        /// <remarks>Запрет «обе ноги пары в воздухе» — двуногий; у зверя в быстрой походке пара отталкивается вместе.</remarks>
        private bool IsInStepWithPartner(int leg)
        {
            return PhaseOf(leg) == PhaseOf(PartnerOf(leg));
        }

        private void BeginStepSequence(int leadingLeg)
        {
            _nextLeg = leadingLeg;
            _lastLeg = NO_LEG;
            _stepPhaseProgress = FULL_PHASE;
            _hasStepSequence = true;
        }

        /// <summary>Ведущая нога: для приставного шага — первая по циклу со стороны движения, иначе первая левая.</summary>
        private int LeadingLegOf(float3 velocity, quaternion rotation)
        {
            float3 local = math.mul(math.inverse(rotation), new float3(velocity.x, 0f, velocity.z));
            int side = LEFT;

            if (math.abs(local.x) > math.abs(local.z))
                side = local.x >= BODY_CENTER ? RIGHT : LEFT;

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
            _stepPhaseProgress = FULL_PHASE;
            _nextLeg = FirstInCycle();
            _lastLeg = NO_LEG;
            _hasStepSequence = false;
            _isStartingUp = false;

            for (int leg = 0; leg < LegCount; leg++)
                _isSteppedOutOfTurn[leg] = false;
        }

        private void Remember(float3 root, float bodyYaw)
        {
            _previousRoot = root;
            _previousBodyYaw = bodyYaw;
        }

        /// <summary>Чем держится тело в этом кадре: от этого ноги шагают, поджаты в полёте или всходят на уступ.</summary>
        private enum BodySupport
        {
            Air,
            Ground,
            StepUp
        }

        /// <summary>Всё, что шаг этого кадра знает о теле и мире: курс, разворот, пояса, перенос, период, мир, настройки.</summary>
        private readonly struct StepFrame
        {
            public readonly quaternion Rotation;
            public readonly float BodyYaw;

            /// <summary>Мгновенная скорость разворота: по ней стопа доворачивается при постановке.</summary>
            public readonly float TurnRate;

            /// <summary>Разворот, который держится: только его можно продлевать на шаг вперёд.</summary>
            public readonly float SteadyTurnRate;

            public readonly LegPairLayout[] Pairs;
            public readonly float SwingSeconds;
            public readonly float SwingShare;
            public readonly float GaitPeriod;
            public readonly IWorld World;
            public readonly CharacterAnimationSettings Settings;

            public StepFrame(
                quaternion rotation,
                float bodyYaw,
                float turnRate,
                float steadyTurnRate,
                LegPairLayout[] pairs,
                float swingSeconds,
                float swingShare,
                float gaitPeriod,
                IWorld world,
                CharacterAnimationSettings settings
            )
            {
                Rotation = rotation;
                BodyYaw = bodyYaw;
                TurnRate = turnRate;
                SteadyTurnRate = steadyTurnRate;
                Pairs = pairs;
                SwingSeconds = swingSeconds;
                SwingShare = swingShare;
                GaitPeriod = gaitPeriod;
                World = world;
                Settings = settings;
            }
        }

        /// <summary>Движение тела в этом кадре на земле: скорость, прошлая скорость и период походки.</summary>
        private readonly struct GroundedMotion
        {
            public readonly float3 Velocity;
            public readonly float BodySpeed;
            public readonly float PreviousBodySpeed;
            public readonly float GaitPeriod;
            public readonly float DeltaTime;
            public readonly CharacterProportions TimingBody;

            public GroundedMotion(
                float3 velocity,
                float bodySpeed,
                float previousBodySpeed,
                float gaitPeriod,
                float deltaTime,
                CharacterProportions timingBody
            )
            {
                Velocity = velocity;
                BodySpeed = bodySpeed;
                PreviousBodySpeed = previousBodySpeed;
                GaitPeriod = gaitPeriod;
                DeltaTime = deltaTime;
                TimingBody = timingBody;
            }
        }
    }
}

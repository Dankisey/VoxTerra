using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    /// <summary>Общий шагатель гуманоидов и существ: готовит кадр и передаёт его текущему сценарию.</summary>
    /// <remarks>Переходы и часы меняются только в Update. Сборщик читает цели через тот же интерфейс, что у остальных слоёв.</remarks>
    public sealed class FootPlacement : IPoseLayer
    {
        private const float INITIAL_REST_SECONDS = 10f;
        private const int LEFT = 0;
        private const int RIGHT = 1;
        private const int FIRST_PAIR = 0;
        private const int BIPED_PAIR_COUNT = 1;
        private const int LEGS_PER_PAIR = 2;
        private const int NO_LEG = -1;

        private readonly FootPlacementMemory _memory;
        private readonly LegPairLayout[] _singlePair = new LegPairLayout[BIPED_PAIR_COUNT];
        private readonly FootPairPlacement _placement;
        private readonly GaitStepScheduler _scheduler;
        private readonly LedgeFootPlacement _ledge;
        private readonly GroundFootPlacement _ground;
        private readonly AirFootPlacement _air;
        private readonly LandingFootPlacement _landing;
        private readonly StepUpFootPlacement _stepUp;
        private FootPlacementScenario _scenario;

        public FootPlacement()
            : this(null, BIPED_PAIR_COUNT, null)
        {
        }

        public FootPlacement(GaitSet gaits)
            : this(gaits, PairCountOf(gaits), null)
        {
        }

        public FootPlacement(GaitSet gaits, CreatureBone[] footBones)
            : this(gaits, PairCountOf(gaits), footBones)
        {
        }

        private FootPlacement(GaitSet gaits, int pairCount, CreatureBone[] footBones)
        {
            _memory = new FootPlacementMemory(gaits, pairCount, footBones);
            FootPlacementConstraints constraints = new FootPlacementConstraints(_memory);
            FootStepPlanner planner = new FootStepPlanner(_memory, constraints);
            _placement = new FootPairPlacement(_memory, constraints);
            _scheduler = new GaitStepScheduler(_memory, planner, constraints);
            _ledge = new LedgeFootPlacement(_memory, _scheduler);
            _ground = new GroundFootPlacement(_memory, _placement, _scheduler, planner, constraints);
            _air = new AirFootPlacement(_memory, constraints);
            _landing = new LandingFootPlacement(_memory, _placement, _scheduler, planner, constraints);
            _stepUp = new StepUpFootPlacement(_memory, _ledge, constraints);
            _scenario = _ground;
        }

        public PoseLayerKind Kind => PoseLayerKind.Stepper;

        /// <summary>Сценарий последнего кадра; следующий переход произойдёт только в Update.</summary>
        public FootPlacementMode Mode => _scenario.Mode;

        public int LegCount => _memory.LegCount;

        public int PairCount => _memory.PairCount;

        public int GaitIndex => _memory.GaitIndex;

        /// <summary>Щиколотка левой стопы первой пары.</summary>
        public float3 LeftFoot => FootOf(LEFT);

        public float3 RightFoot => FootOf(RIGHT);
        public float LeftYaw => FootYawOf(LEFT);
        public float RightYaw => FootYawOf(RIGHT);
        public float LeftPitch => FootPitchOf(LEFT);
        public float RightPitch => FootPitchOf(RIGHT);

        /// <summary>Фаза походки, защёлкнутая на отрывах ног, чтобы не жить своей жизнью: от неё идут мах рук и качание корпуса.</summary>
        public float GaitPhase => _memory.GaitPhase;

        /// <summary>Скорость видимого тела по смещению корня за кадр: вторичное движение отвечает экрану, а не симуляции.</summary>
        public float3 BodyVelocity => _memory.BodyVelocity;

        /// <summary>Насколько тело идёт: 0 — стоит, 1 — идёт; сглажено, чтобы стопа позы не дёргалась на каждом шаге.</summary>
        public float WalkingShare => _memory.WalkingShare;

        public bool IsAirborne => _memory.WasAirborne;

        public bool IsStepping => _memory.CountStepping() > 0;
        public bool IsLeftPlanted => IsPlanted(LEFT);
        public bool IsRightPlanted => IsPlanted(RIGHT);
        public float3 LeftHome => FootHomeOf(LEFT);
        public float3 RightHome => FootHomeOf(RIGHT);

        public float3 Hip => HipOf(FIRST_PAIR);

        public int LegOf(CreatureBone bone)
        {
            return _memory.LegOf(bone);
        }

        public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
        {
            return _scenario.TryGetTarget(bone, frame, out target);
        }

        public float3 FootOf(int leg)
        {
            return _memory.StateOf(leg).Rendered;
        }

        public float FootYawOf(int leg)
        {
            return _memory.StateOf(leg).RenderedYaw;
        }

        /// <summary>Угол носка стопы вниз, радианы.</summary>
        public float FootPitchOf(int leg)
        {
            return _memory.StateOf(leg).Pitch;
        }

        public bool IsPlanted(int leg)
        {
            return _memory.StateOf(leg).Mode == FootMode.Planted;
        }

        /// <summary>Дом стопы — точка, к которой её тянет тело.</summary>
        public float3 FootHomeOf(int leg)
        {
            return _memory.HomeOf(leg);
        }

        public bool IsPairHopping(int pair)
        {
            return _memory.Pairs[pair].IsHopping;
        }

        /// <summary>Сустав пояса в мире — таз или плечи.</summary>
        public float3 HipOf(int pair)
        {
            return _memory.Pairs[pair].Hip;
        }

        /// <summary>Кадр двуногого. Корень — ступни, поворот — курс корпуса.</summary>
        /// <param name="isGrounded">Флаг опоры из симуляции: щуп объявлял приземление задолго до касания.</param>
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
            _memory.StepUpDirection = stepDirection;

            Place(root, rotation, _singlePair, BodySupport.StepUp, deltaTime, world, settings);
        }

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
            if (pairs.Length != _memory.PairCount)
                throw new ArgumentException("Шагатель собран на " + _memory.PairCount + " пар ног, а пришло " + pairs.Length + ".", nameof(pairs));

            float3 shift = root - _memory.PreviousRoot;
            float bodyYaw = MovementStep.YawOf(rotation);
            bool isTeleport = math.length(shift) > settings.Legs.TeleportThreshold;
            bool isGrounded = support != BodySupport.Air;

            _memory.Rotation = rotation;
            _memory.TimingPair = FootPairPlacement.TimingPairOf(pairs);

            bool isReset = _memory.IsInitialized == false || isTeleport;

            _placement.UpdatePairs(root, rotation, pairs, isGrounded, isReset, deltaTime, world, settings);
            _placement.UpdateHomes(rotation, pairs, isGrounded, world, settings);

            if (isReset)
            {
                ResetPlacement(root, bodyYaw);
                _scenario = _ground;

                return;
            }

            float3 previousVelocity = _memory.BodyVelocity;
            float3 velocity = deltaTime > 0f ? shift / deltaTime : float3.zero;
            _memory.BodyVelocity = velocity;

            for (int pair = 0; pair < _memory.PairCount; pair++)
                _memory.Pairs[pair].Velocity = _placement.PairVelocityOf(pair, pairs[pair], velocity, deltaTime);

            float turnRate = deltaTime > 0f ? FootStepper.WrappedAngle(bodyYaw - _memory.PreviousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);
            _memory.SteadyTurn.Track(turnRate, deltaTime, settings.Legs.SteadyTurnTimeConstant);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float previousBodySpeed = math.length(new float3(previousVelocity.x, 0f, previousVelocity.z));
            float walkingTarget = math.saturate(bodySpeed / settings.Legs.WalkingFootSpeed);
            _memory.WalkingShare = FootStepper.SmoothedScalar(_memory.WalkingShare, walkingTarget, deltaTime, settings.Legs.WalkingFootTimeConstant);

            _scheduler.SelectGait(bodySpeed);

            float swingShare = _memory.SwingShareOf(settings);
            CharacterProportions timingBody = pairs[_memory.TimingPair].Body;
            float gaitPeriod = FootStepper.GaitPeriodOf(bodySpeed, PacingTurnRateOf(turnRate), timingBody, swingShare, settings);
            float swingSeconds = FootStepper.SwingSecondsForPeriod(gaitPeriod, swingShare, settings);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _memory.StateOf(leg).SecondsSinceStep += deltaTime;

            FootPlacementFrame frame = new FootPlacementFrame(
                root, velocity, bodySpeed, previousBodySpeed, deltaTime, timingBody,
                rotation, bodyYaw, turnRate, _memory.SteadyTurn.TurnRate, pairs,
                swingSeconds, swingShare, gaitPeriod, world, settings
            );

            if (isGrounded == false)
            {
                _scenario = _air;
            }
            else
            {
                bool isSteppingUp = support == BodySupport.StepUp && _ledge.TryBegin(frame, root);

                if (isSteppingUp)
                {
                    _scenario = _stepUp;
                }
                else
                {
                    _ledge.FinishSteppingUp();
                    _scenario = _memory.WasAirborne || _memory.HasLandingFeet() ? _landing : _ground;
                }
            }

            _scenario.Advance(frame);
        }

        /// <remarks>
        /// Двуногий берёт мгновенный разворот. У поясов, вынесенных от корня, рывок курса на один кадр сокращал
        /// период, и лапы начинали семенить.
        /// </remarks>
        private float PacingTurnRateOf(float turnRate)
        {
            return _memory.PairCount > BIPED_PAIR_COUNT ? _memory.SteadyTurn.TurnRate : turnRate;
        }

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

        private void ResetPlacement(float3 root, float bodyYaw)
        {
            _memory.IsInitialized = true;
            _memory.WasAirborne = false;
            _memory.LeadingLedgeLeg = NO_LEG;
            _memory.GaitIndex = 0;
            _memory.WalkingShare = 0f;
            _memory.SteadyTurn.Reset();

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                FootMotion.Plant(ref _memory.StateOf(leg), _memory.HomeOf(leg), bodyYaw);
                _memory.StateOf(leg).SecondsSinceStep = INITIAL_REST_SECONDS;
                _memory.StateOf(leg).Pitch = 0f;
            }

            _memory.IsStoppingRecovery = false;

            _scheduler.ResetStepSequence();
            Remember(root, bodyYaw);
        }

        private void Remember(float3 root, float bodyYaw)
        {
            _memory.PreviousRoot = root;
            _memory.PreviousBodyYaw = bodyYaw;
        }

        private enum BodySupport
        {
            Air,
            Ground,
            StepUp
        }
    }
}

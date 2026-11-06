using System;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using _Project.Code.Client.Presentation.Characters.Actions;

namespace _Project.Code.Client.Presentation.Characters.Locomotion
{
    public sealed class FootPlacement : IPoseLayer
    {
        private const float INITIAL_REST_SECONDS = 10f;
        private const int LEFT = 0;
        private const int RIGHT = 1;
        private const int FIRST_PAIR = 0;
        private const int BIPED_PAIR_COUNT = 1;
        private const int NO_LEG = -1;
        private const float RUNNING = 1f;
        private const float WALKING = 0f;

        private readonly FootPlacementMemory _memory;
        private readonly LegPairLayout[] _singlePair;
        private readonly FootPairPlacement _placement;
        private readonly GaitStepScheduler _scheduler;
        private readonly LedgeFootPlacement _ledge;
        private readonly GroundFootPlacement _ground;
        private readonly AirFootPlacement _air;
        private readonly LandingFootPlacement _landing;
        private readonly StepUpFootPlacement _stepUp;
        private FootPlacementScenario _scenario;
        private readonly FootCadence _footCadence;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootPairTargets _footPairTargets;
        private readonly FootReach _footReach;
        private readonly FootReachLimit _footReachLimit;
        private readonly FootStepper _footStepper;
        private readonly FootTurnRules _footTurnRules;
        private readonly MovementStep _movementStep;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly StepLayoutCalculator _stepLayoutCalculator;

        public FootPlacement(
            FootCadence footCadenceDependency,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootPairTargets footPairTargetsDependency,
            FootReach footReachDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            MovementStep movementStepDependency,
            PairGroundProbe pairGroundProbeDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : this(null, BIPED_PAIR_COUNT, null,
            footCadenceDependency: footCadenceDependency,
            footGroundQueryDependency: footGroundQueryDependency,
            footLegIndicesDependency: footLegIndicesDependency,
            footMotionDependency: footMotionDependency,
            footMotionMathDependency: footMotionMathDependency,
            footPairTargetsDependency: footPairTargetsDependency,
            footReachDependency: footReachDependency,
            footReachLimitDependency: footReachLimitDependency,
            footStepperDependency: footStepperDependency,
            footTurnRulesDependency: footTurnRulesDependency,
            movementStepDependency: movementStepDependency,
            pairGroundProbeDependency: pairGroundProbeDependency,
            stepLayoutCalculatorDependency: stepLayoutCalculatorDependency,
            bonePlacementDependency: bonePlacementDependency,
            dodgePoseDependency: dodgePoseDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footPairTargets = footPairTargetsDependency;
            _footReach = footReachDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _movementStep = movementStepDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _singlePair = new LegPairLayout[BIPED_PAIR_COUNT];
        }

        public FootPlacement(GaitSet gaits,
            FootCadence footCadenceDependency,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootPairTargets footPairTargetsDependency,
            FootReach footReachDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            MovementStep movementStepDependency,
            PairGroundProbe pairGroundProbeDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : this(gaits,
            footPairTargetsDependency.PairCountOf(gaits), null,
            footCadenceDependency: footCadenceDependency,
            footGroundQueryDependency: footGroundQueryDependency,
            footLegIndicesDependency: footLegIndicesDependency,
            footMotionDependency: footMotionDependency,
            footMotionMathDependency: footMotionMathDependency,
            footPairTargetsDependency: footPairTargetsDependency,
            footReachDependency: footReachDependency,
            footReachLimitDependency: footReachLimitDependency,
            footStepperDependency: footStepperDependency,
            footTurnRulesDependency: footTurnRulesDependency,
            movementStepDependency: movementStepDependency,
            pairGroundProbeDependency: pairGroundProbeDependency,
            stepLayoutCalculatorDependency: stepLayoutCalculatorDependency,
            bonePlacementDependency: bonePlacementDependency,
            dodgePoseDependency: dodgePoseDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footPairTargets = footPairTargetsDependency;
            _footReach = footReachDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _movementStep = movementStepDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
        }

        public FootPlacement(GaitSet gaits, CreatureBone[] footBones,
            FootCadence footCadenceDependency,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootPairTargets footPairTargetsDependency,
            FootReach footReachDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            MovementStep movementStepDependency,
            PairGroundProbe pairGroundProbeDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
            : this(gaits,
            footPairTargetsDependency.PairCountOf(gaits), footBones,
            footCadenceDependency: footCadenceDependency,
            footGroundQueryDependency: footGroundQueryDependency,
            footLegIndicesDependency: footLegIndicesDependency,
            footMotionDependency: footMotionDependency,
            footMotionMathDependency: footMotionMathDependency,
            footPairTargetsDependency: footPairTargetsDependency,
            footReachDependency: footReachDependency,
            footReachLimitDependency: footReachLimitDependency,
            footStepperDependency: footStepperDependency,
            footTurnRulesDependency: footTurnRulesDependency,
            movementStepDependency: movementStepDependency,
            pairGroundProbeDependency: pairGroundProbeDependency,
            stepLayoutCalculatorDependency: stepLayoutCalculatorDependency,
            bonePlacementDependency: bonePlacementDependency,
            dodgePoseDependency: dodgePoseDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footPairTargets = footPairTargetsDependency;
            _footReach = footReachDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _movementStep = movementStepDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
        }

        private FootPlacement(GaitSet gaits, int pairCount, CreatureBone[] footBones,
            FootCadence footCadenceDependency,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootMotionMath footMotionMathDependency,
            FootPairTargets footPairTargetsDependency,
            FootReach footReachDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            MovementStep movementStepDependency,
            PairGroundProbe pairGroundProbeDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            BonePlacement bonePlacementDependency,
            DodgePose dodgePoseDependency
        )
        {
            _footCadence = footCadenceDependency;
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footMotionMath = footMotionMathDependency;
            _footPairTargets = footPairTargetsDependency;
            _footReach = footReachDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _movementStep = movementStepDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _memory = new FootPlacementMemory(gaits, pairCount, footBones, footLegIndicesDependency: _footLegIndices, footMotionMathDependency: _footMotionMath);
            FootPlacementConstraints constraints = new FootPlacementConstraints(_memory,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footReachDependency: _footReach,
                footReachLimitDependency: _footReachLimit,
                footStepperDependency: _footStepper,
                footTurnRulesDependency: _footTurnRules
            );
            FootStepPlanner planner = new FootStepPlanner(_memory, constraints,
                footCadenceDependency: _footCadence,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footMotionMathDependency: _footMotionMath,
                footReachDependency: _footReach,
                footStepperDependency: _footStepper,
                footTurnRulesDependency: _footTurnRules,
                stepLayoutCalculatorDependency: _stepLayoutCalculator
            );
            _placement = new FootPairPlacement(_memory, constraints,
                footGroundQueryDependency: _footGroundQuery,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footMotionMathDependency: _footMotionMath,
                footPairTargetsDependency: _footPairTargets,
                pairGroundProbeDependency: _pairGroundProbe
            );
            _scheduler = new GaitStepScheduler(_memory, planner, constraints,
                footCadenceDependency: _footCadence,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footStepperDependency: _footStepper
            );
            _ledge = new LedgeFootPlacement(_memory, _scheduler,
                footGroundQueryDependency: _footGroundQuery,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footReachLimitDependency: _footReachLimit
            );
            _ground = new GroundFootPlacement(_memory, _placement, _scheduler, planner, constraints,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                bonePlacementDependency: bonePlacementDependency,
                dodgePoseDependency: dodgePoseDependency
            );
            _air = new AirFootPlacement(_memory, constraints,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footPairTargetsDependency: _footPairTargets,
                bonePlacementDependency: bonePlacementDependency,
                dodgePoseDependency: dodgePoseDependency
            );
            _landing = new LandingFootPlacement(_memory, _placement, _scheduler, planner, constraints,
                footMotionDependency: _footMotion,
                bonePlacementDependency: bonePlacementDependency,
                dodgePoseDependency: dodgePoseDependency,
                footLegIndicesDependency: _footLegIndices
            );
            _stepUp = new StepUpFootPlacement(_memory, _ledge, constraints,
                footMotionDependency: _footMotion,
                bonePlacementDependency: bonePlacementDependency,
                dodgePoseDependency: dodgePoseDependency
            );
            _scenario = _ground;
        }

        public PoseLayerKind Kind => PoseLayerKind.Stepper;

        public FootPlacementMode Mode => _scenario.Mode;

        public int LegCount => _memory.LegCount;

        public int PairCount => _memory.PairCount;

        public int GaitIndex => _memory.GaitIndex;

        public float3 LeftFoot => FootOf(LEFT);

        public float3 RightFoot => FootOf(RIGHT);
        public float LeftYaw => FootYawOf(LEFT);
        public float RightYaw => FootYawOf(RIGHT);
        public float LeftPitch => FootPitchOf(LEFT);
        public float RightPitch => FootPitchOf(RIGHT);

        public float GaitPhase => _memory.GaitPhase;

        public float RunShare => _memory.RunShare;

        public float3 BodyVelocity => _memory.BodyVelocity;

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

        public float FootPitchOf(int leg)
        {
            return _memory.StateOf(leg).Pitch;
        }

        public bool IsPlanted(int leg)
        {
            return _memory.StateOf(leg).Mode == FootMode.Planted;
        }

        public float3 FootHomeOf(int leg)
        {
            return _memory.HomeOf(leg);
        }

        public bool IsPairHopping(int pair)
        {
            return _memory.Pairs[pair].IsHopping;
        }

        public float3 HipOf(int pair)
        {
            return _memory.Pairs[pair].Hip;
        }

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

        public void UpdateRunShare(bool isRunning, float deltaTime, CharacterAnimationSettings settings)
        {
            float target = isRunning ? RUNNING : WALKING;
            _memory.RunShare = _footMotionMath.SmoothedScalar(_memory.RunShare, target, deltaTime, settings.Legs.RunBlendTimeConstant);
        }

        // A body with its own heading never turns to face its travel, so its feet never catch up with that heading.
        public void UpdateOwnHeading(bool hasOwnHeading)
        {
            _memory.HasOwnHeading = hasOwnHeading;
        }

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

        private BodySupport SupportOf(bool isGrounded)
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
                throw new ArgumentException("Stepper expects " + _memory.PairCount + " leg pairs, but received " + pairs.Length + ".", nameof(pairs));

            float3 shift = root - _memory.PreviousRoot;
            float bodyYaw = _movementStep.YawOf(rotation);
            bool isTeleport = math.length(shift) > settings.Legs.TeleportThreshold;
            bool isGrounded = support != BodySupport.Air;

            _memory.Rotation = rotation;
            _memory.TimingPair = _footPairTargets.TimingPairOf(pairs);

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

            float turnRate = deltaTime > 0f ? _footMotionMath.WrappedAngle(bodyYaw - _memory.PreviousBodyYaw) / deltaTime : 0f;

            Remember(root, bodyYaw);
            _memory.HeadingCatchUpTurn = HeadingCatchUpTurnOf(velocity, bodyYaw, settings);
            bool isCatchingUpWithHeading = _memory.HeadingCatchUpTurn != 0f;
            _memory.SteadyTurn.Track(isCatchingUpWithHeading ? 0f : turnRate, deltaTime, settings.Legs.SteadyTurnTimeConstant);

            float bodySpeed = math.length(new float3(velocity.x, 0f, velocity.z));
            float previousBodySpeed = math.length(new float3(previousVelocity.x, 0f, previousVelocity.z));
            float walkingTarget = math.saturate(bodySpeed / settings.Legs.WalkingFootSpeed);
            _memory.WalkingShare = _footMotionMath.SmoothedScalar(_memory.WalkingShare, walkingTarget, deltaTime, settings.Legs.WalkingFootTimeConstant);

            _scheduler.SelectGait(bodySpeed);

            StrideShape stride = _memory.StrideShapeOf(settings);
            CharacterProportions timingBody = pairs[_memory.TimingPair].Body;
            float gaitPeriod = _footCadence.GaitPeriodOf(bodySpeed, PacingTurnRateOf(turnRate), timingBody, stride, settings);
            float swingSeconds = _footCadence.SwingSecondsForPeriod(gaitPeriod, stride, settings);

            for (int leg = 0; leg < _memory.LegCount; leg++)
                _memory.StateOf(leg).SecondsSinceStep += deltaTime;

            FootPlacementFrame frame = new FootPlacementFrame(
                root, velocity, bodySpeed, previousBodySpeed, deltaTime, timingBody,
                rotation, bodyYaw, turnRate, _memory.SteadyTurn.TurnRate, pairs,
                swingSeconds, stride, _memory.SwingArcHeightOf(settings), gaitPeriod, world, settings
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

        // Turning to face a new heading is handled by turn steps; pacing the gait by it would mince every direction change.
        private float PacingTurnRateOf(float turnRate)
        {
            bool isCatchingUpWithHeading = _memory.HeadingCatchUpTurn != 0f;

            if (isCatchingUpWithHeading)
                return 0f;

            return _memory.PairCount > BIPED_PAIR_COUNT ? _memory.SteadyTurn.TurnRate : turnRate;
        }

        // A body far from its travel heading is turning to face it, not walking an arc, so it keeps no steady turn
        // until the gap stops closing.
        private float HeadingCatchUpTurnOf(float3 velocity, float bodyYaw, CharacterAnimationSettings settings)
        {
            float2 travel = new float2(velocity.x, velocity.z);
            bool isStill = math.lengthsq(travel) <= math.EPSILON;

            if (isStill || _memory.HasOwnHeading)
                return 0f;

            float headingYaw = math.atan2(travel.x, travel.y);
            float turnLeft = _footMotionMath.WrappedAngle(headingYaw - bodyYaw);
            bool isFarFromTheHeading = math.abs(turnLeft) > math.radians(settings.Legs.HeadingCatchUpDegrees);
            bool wasCatchingUp = _memory.HeadingCatchUpTurn != 0f;
            bool isStillClosingIn = wasCatchingUp && math.abs(turnLeft) < math.abs(_memory.HeadingCatchUpTurn) - math.EPSILON;
            bool isCatchingUp = isFarFromTheHeading || isStillClosingIn;

            return isCatchingUp ? turnLeft : 0f;
        }

        private void ResetPlacement(float3 root, float bodyYaw)
        {
            _memory.IsInitialized = true;
            _memory.WasAirborne = false;
            _memory.LeadingLedgeLeg = NO_LEG;
            _memory.GaitIndex = 0;
            _memory.WalkingShare = 0f;
            _memory.SteadyTurn.Reset();
            _memory.HeadingCatchUpTurn = 0f;

            for (int leg = 0; leg < _memory.LegCount; leg++)
            {
                _footMotion.Plant(ref _memory.StateOf(leg), _memory.HomeOf(leg), bodyYaw);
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

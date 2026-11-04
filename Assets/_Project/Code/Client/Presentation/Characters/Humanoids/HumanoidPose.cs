using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Hands;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.World;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Client.Presentation.Characters.Humanoids
{
    public sealed class HumanoidPose
    {
        private const float AIMING = 1f;
        private const float NOT_AIMING = 0f;

        private readonly CreatureRigView _rig;
        private readonly CharacterAnimationSettings _settings;
        private readonly FootPlacement _feet;
        private readonly BodyMotion _body;
        private readonly RigSmoothing _rigSmoothing = new RigSmoothing();
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly ActionPoseSampler _actions;
        private readonly List<IPoseLayer> _orderedLayers = new List<IPoseLayer>();

        private float _aimStance;
        private float _guardStanceDegrees;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly ArmReachLimiter _armReachLimiter;
        private readonly BonePlacement _bonePlacement;
        private readonly BowAim _bowAim;
        private readonly BowMotion _bowMotion;
        private readonly ClimbHoldBlender _climbHoldBlender;
        private readonly ClimbHoldFinder _climbHoldFinder;
        private readonly ClimbHoldSeparator _climbHoldSeparator;
        private readonly ClimbLimbCycle _climbLimbCycle;
        private readonly ClimbPoseBones _climbPoseBones;
        private readonly ClimbPoseProgress _climbPoseProgress;
        private readonly ClimbTrackPhaseReader _climbTrackPhaseReader;
        private readonly ClimbTransition _climbTransition;
        private readonly DodgePose _dodgePose;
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
        private readonly GripReachFactory _gripReachFactory;
        private readonly HandBonePicker _handBonePicker;
        private readonly HumanoidLayerOrderFactory _humanoidLayerOrderFactory;
        private readonly HumanoidLayerOrderValidator _humanoidLayerOrderValidator;
        private readonly LookDirection _lookDirection;
        private readonly MovementStep _movementStep;
        private readonly OverhangClearance _overhangClearance;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly PartTurn _partTurn;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly StepLayoutCalculator _stepLayoutCalculator;
        private readonly TorsoTurn _torsoTurn;
        private readonly WallFinder _wallFinder;
        private readonly WallGrip _wallGrip;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly WallLimbReach _wallLimbReach;

        public HumanoidPose(
            CreatureRigView rig,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency,
            ArmReachLimiter armReachLimiterDependency,
            BonePlacement bonePlacementDependency,
            BowAim bowAimDependency,
            BowMotion bowMotionDependency,
            ClimbHoldBlender climbHoldBlenderDependency,
            ClimbHoldFinder climbHoldFinderDependency,
            ClimbHoldSeparator climbHoldSeparatorDependency,
            ClimbLimbCycle climbLimbCycleDependency,
            ClimbPoseBones climbPoseBonesDependency,
            ClimbPoseProgress climbPoseProgressDependency,
            ClimbTrackPhaseReader climbTrackPhaseReaderDependency,
            ClimbTransition climbTransitionDependency,
            DodgePose dodgePoseDependency,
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
            GripReachFactory gripReachFactoryDependency,
            HandBonePicker handBonePickerDependency,
            HumanoidLayerOrderFactory humanoidLayerOrderFactoryDependency,
            HumanoidLayerOrderValidator humanoidLayerOrderValidatorDependency,
            LookDirection lookDirectionDependency,
            MovementStep movementStepDependency,
            OverhangClearance overhangClearanceDependency,
            PairGroundProbe pairGroundProbeDependency,
            PartTurn partTurnDependency,
            PoseTrackSampler poseTrackSamplerDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            TorsoTurn torsoTurnDependency,
            WallFinder wallFinderDependency,
            WallGrip wallGripDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            WallLimbReach wallLimbReachDependency,
            CombatantRenderParts renderParts = null
        )
        {
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
            _wallLimbReach = wallLimbReachDependency;
            _actionMotionFinder = actionMotionFinderDependency;
            _actionPoseTiming = actionPoseTimingDependency;
            _armReachLimiter = armReachLimiterDependency;
            _bonePlacement = bonePlacementDependency;
            _bowAim = bowAimDependency;
            _bowMotion = bowMotionDependency;
            _climbHoldBlender = climbHoldBlenderDependency;
            _climbHoldFinder = climbHoldFinderDependency;
            _climbHoldSeparator = climbHoldSeparatorDependency;
            _climbLimbCycle = climbLimbCycleDependency;
            _climbPoseBones = climbPoseBonesDependency;
            _climbPoseProgress = climbPoseProgressDependency;
            _climbTrackPhaseReader = climbTrackPhaseReaderDependency;
            _climbTransition = climbTransitionDependency;
            _dodgePose = dodgePoseDependency;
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
            _gripReachFactory = gripReachFactoryDependency;
            _handBonePicker = handBonePickerDependency;
            _humanoidLayerOrderFactory = humanoidLayerOrderFactoryDependency;
            _humanoidLayerOrderValidator = humanoidLayerOrderValidatorDependency;
            _lookDirection = lookDirectionDependency;
            _movementStep = movementStepDependency;
            _overhangClearance = overhangClearanceDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _partTurn = partTurnDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _torsoTurn = torsoTurnDependency;
            _wallFinder = wallFinderDependency;
            _wallGrip = wallGripDependency;
            SwimPose = new CharacterSwimPose(
                movementStepDependency: _movementStep,
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
            FallPose = new CharacterFallPose(
                movementStepDependency: _movementStep,
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
            CarriedPose = new CharacterCarriedPose(
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
            GlidePose = new CharacterGlidePose(
                movementStepDependency: _movementStep,
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
            ClimbPose = new CharacterClimbPose(
                climbHoldBlenderDependency: _climbHoldBlender,
                climbHoldFinderDependency: _climbHoldFinder,
                climbHoldSeparatorDependency: _climbHoldSeparator,
                climbLimbCycleDependency: _climbLimbCycle,
                climbPoseBonesDependency: _climbPoseBones,
                climbPoseProgressDependency: _climbPoseProgress,
                climbTrackPhaseReaderDependency: _climbTrackPhaseReader,
                climbTransitionDependency: _climbTransition,
                movementStepDependency: _movementStep,
                overhangClearanceDependency: _overhangClearance,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallFinderDependency: _wallFinder,
                wallGripDependency: _wallGrip,
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                wallLimbReachDependency: _wallLimbReach
            );
            _feet = new FootPlacement(
                footCadenceDependency: _footCadence,
                footGroundQueryDependency: _footGroundQuery,
                footLegIndicesDependency: _footLegIndices,
                footMotionDependency: _footMotion,
                footMotionMathDependency: _footMotionMath,
                footPairTargetsDependency: _footPairTargets,
                footReachDependency: _footReach,
                footReachLimitDependency: _footReachLimit,
                footStepperDependency: _footStepper,
                footTurnRulesDependency: _footTurnRules,
                movementStepDependency: _movementStep,
                pairGroundProbeDependency: _pairGroundProbe,
                stepLayoutCalculatorDependency: _stepLayoutCalculator,
                bonePlacementDependency: _bonePlacement,
                dodgePoseDependency: _dodgePose
            );
            _body = new BodyMotion(
                armReachLimiterDependency: _armReachLimiter,
                dodgePoseDependency: _dodgePose,
                footMotionMathDependency: _footMotionMath,
                movementStepDependency: _movementStep
            );
            _rig = rig;
            _settings = settings;
            _actions = new ActionPoseSampler(combatCatalog, presentationCatalog, settings,
                actionMotionFinderDependency: _actionMotionFinder,
                actionPoseTimingDependency: _actionPoseTiming
            );
            Equipment = new CharacterEquipment(rig, weaponAssembler, gliderAssembler, combatCatalog, presentationCatalog, settings, _actions, renderParts ?? new CombatantRenderParts(),
                actionMotionFinderDependency: _actionMotionFinder,
                actionPoseTimingDependency: _actionPoseTiming
            );
            StepperLayer = new StepperLayer(_feet, settings);
            BodyMotionLayer = new BodyMotionLayer(this, settings, bonePlacementDependency: _bonePlacement);
            StrikeLayer = new StrikeLayer(this,
                bonePlacementDependency: _bonePlacement,
                bowMotionDependency: _bowMotion,
                footReachDependency: _footReach,
                partTurnDependency: _partTurn,
                torsoTurnDependency: _torsoTurn,
                pairGroundProbeDependency: _pairGroundProbe,
                poseTrackSamplerDependency: _poseTrackSampler
            );
            OffHandLayer = new OffHandLayer(this, StrikeLayer, gripReachFactoryDependency: _gripReachFactory);
            BowLayer = new BowLayer(this, settings,
                bonePlacementDependency: _bonePlacement,
                bowAimDependency: _bowAim,
                bowMotionDependency: _bowMotion,
                footMotionMathDependency: _footMotionMath,
                footReachDependency: _footReach,
                handBonePickerDependency: _handBonePicker,
                lookDirectionDependency: _lookDirection,
                movementStepDependency: _movementStep,
                partTurnDependency: _partTurn,
                torsoTurnDependency: _torsoTurn,
                pairGroundProbeDependency: _pairGroundProbe,
                poseTrackSamplerDependency: _poseTrackSampler
            );
            DamageLeanLayer = new DamageLeanLayer(_hitReaction);
            FallLayer = new OverlayPoseLayer(PoseLayerKind.Fall, FallPose);
            ClimbLayer = new OverlayPoseLayer(PoseLayerKind.Climb, ClimbPose);
            SwimLayer = new OverlayPoseLayer(PoseLayerKind.Swim, SwimPose);
            GlideLayer = new OverlayPoseLayer(PoseLayerKind.Glide, GlidePose);
            CarriedLayer = new OverlayPoseLayer(PoseLayerKind.Carried, CarriedPose);
            HandReachLayer = new HandReachLayer();
            StaggerSeatLayer = new PoseTrackLayer(PoseLayerKind.StaggerSeat, _feet,
                bonePlacementDependency: _bonePlacement,
                bowMotionDependency: _bowMotion,
                footReachDependency: _footReach,
                pairGroundProbeDependency: _pairGroundProbe,
                partTurnDependency: _partTurn,
                poseTrackSamplerDependency: _poseTrackSampler,
                torsoTurnDependency: _torsoTurn
            );
            StaggerHeadLayer = new StaggerHeadLayer(HeadStagger);
            BellyLayer = new BellyLayer(Belly);
            StepUp = new StepUpSmoothing(_footMotionMath);
            Tail = new TailMotion(footMotionMathDependency: _footMotionMath, movementStepDependency: _movementStep);
            TailLayer = new TailLayer(Tail);
            HandShapeLayer = new HandShapeLayer(HandShapes);
        }

        public CreatureRigView Rig => _rig;

        public CharacterEquipment Equipment { get; }

        public FootPlacement Feet => _feet;

        public BodyMotion Body => _body;

        public CharacterHitReaction HitReaction => _hitReaction;

        public StaggerHeadMotion HeadStagger { get; } = new StaggerHeadMotion();

        public StaggerSeatFader StaggerSeat { get; } = new StaggerSeatFader();

        public BellyMotion Belly { get; } = new BellyMotion();

        public TailMotion Tail { get; }

        public StepUpSmoothing StepUp { get; }

        public HandShapeMotion HandShapes { get; } = new HandShapeMotion();

        public CharacterClimbPose ClimbPose { get; }
        public CharacterSwimPose SwimPose { get; }
        public CharacterFallPose FallPose { get; }
        public CharacterGlidePose GlidePose { get; }
        public CharacterCarriedPose CarriedPose { get; }
        public StepperLayer StepperLayer { get; }

        public BodyMotionLayer BodyMotionLayer { get; }

        public StrikeLayer StrikeLayer { get; }

        public OffHandLayer OffHandLayer { get; }

        public BowLayer BowLayer { get; }

        public float BowPhaseElapsedTicks => _actions.BowPhaseElapsedTicks;

        public DamageLeanLayer DamageLeanLayer { get; }

        public OverlayPoseLayer FallLayer { get; }

        public OverlayPoseLayer ClimbLayer { get; }

        public OverlayPoseLayer SwimLayer { get; }

        public OverlayPoseLayer GlideLayer { get; }

        public OverlayPoseLayer CarriedLayer { get; }

        public HandReachLayer HandReachLayer { get; }

        public PoseTrackLayer StaggerSeatLayer { get; }

        public StaggerHeadLayer StaggerHeadLayer { get; }

        public BellyLayer BellyLayer { get; }

        public TailLayer TailLayer { get; }

        public HandShapeLayer HandShapeLayer { get; }

        public IReadOnlyList<IPoseLayer> Layers
        {
            get
            {
                if (_orderedLayers.Count == 0)
                    OrderLayers();

                return _orderedLayers;
            }
        }

        public CreatureBone FreeHand
        {
            get
            {
                bool holdsWeapon = Equipment.TryGetPosedPieceOnHand(out WeaponHold weaponHold);
                bool isFreeLeft = holdsWeapon == false || weaponHold.Bone == CreatureBone.RightHand;

                return isFreeLeft ? CreatureBone.LeftHand : CreatureBone.RightHand;
            }
        }

        public CreatureBone FirstHand => Equipment.TryGetHeldPiece(out WeaponHold hold) ? hold.Bone : CreatureBone.RightHand;

        public bool TryGetStrikeMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            return _actions.TryGetStrikeMoment(action, tick, alpha, out moment, out weight);
        }

        public bool TryGetBowMoment(in HumanoidActionInput action, uint tick, float alpha, out PoseTrackMoment moment, out float weight)
        {
            return _actions.TryGetBowMoment(action, tick, alpha, out moment, out weight);
        }

        public void SmoothRig(in HumanoidPoseInput input)
        {
            if (input.NeedsOwnSmoothing == false)
            {
                _rigSmoothing.Reset();

                return;
            }

            _rigSmoothing.Sample(input.Clock.Tick, input.RootPosition, input.RootRotation);
            _rig.transform.SetPositionAndRotation(_rigSmoothing.PositionAt(input.Clock.Alpha), _rigSmoothing.RotationAt(input.Clock.Alpha));
        }

        public float AdvanceAimStance(bool isAiming, float deltaTime)
        {
            float target = isAiming ? AIMING : NOT_AIMING;
            _aimStance = _footMotionMath.SmoothedScalar(_aimStance, target, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _aimStance;
        }

        public float AdvanceGuardStance(float targetDegrees, float deltaTime)
        {
            _guardStanceDegrees = _footMotionMath.SmoothedScalar(_guardStanceDegrees, targetDegrees, deltaTime, _settings.Pose.AimStanceTimeConstant);

            return _guardStanceDegrees;
        }

        public void RefreshWeapon(in HumanoidActionInput action)
        {
            bool isArmed = action.IsCombatMode
                && StaggerSeat.IsSupportingGround == false
                && ClimbPose.IsHoldingWall == false
                && SwimPose.IsStroking == false
                && GlidePose.IsHoldingBar == false
                && CarriedPose.IsFlailing == false;

            Equipment.RefreshWeapon(action, isArmed);
        }
        private void OrderLayers()
        {
            PoseLayerKind[] order = _settings.LayerOrder;

            if (_humanoidLayerOrderValidator.IsCompleteLayerOrder(order) == false)
            {
                Debug.LogError($"{nameof(CharacterAnimationSettings)}: pose layer order must list each layer exactly once; using default order");
                order = _humanoidLayerOrderFactory.DefaultLayerOrder();
            }

            foreach (PoseLayerKind kind in order)
                _orderedLayers.Add(LayerOf(kind));
        }

        private IPoseLayer LayerOf(PoseLayerKind kind)
        {
            return kind switch
            {
                PoseLayerKind.Stepper => StepperLayer,

                PoseLayerKind.BodyMotion => BodyMotionLayer,

                PoseLayerKind.Strike => StrikeLayer,

                PoseLayerKind.OffHand => OffHandLayer,

                PoseLayerKind.Bow => BowLayer,

                PoseLayerKind.DamageLean => DamageLeanLayer,

                PoseLayerKind.Fall => FallLayer,

                PoseLayerKind.Climb => ClimbLayer,

                PoseLayerKind.Swim => SwimLayer,

                PoseLayerKind.Glide => GlideLayer,

                PoseLayerKind.Carried => CarriedLayer,

                PoseLayerKind.HandReach => HandReachLayer,

                PoseLayerKind.StaggerSeat => StaggerSeatLayer,

                PoseLayerKind.StaggerHead => StaggerHeadLayer,

                PoseLayerKind.Belly => BellyLayer,

                PoseLayerKind.Tail => TailLayer,

                PoseLayerKind.HandShape => HandShapeLayer,

                _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "layer has no object")
            };
        }

    }
}

using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Effects;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Combat.Aiming;

namespace _Project.Code.Client.Presentation.Mobs
{
    public struct MobPoseFrame
    {
        public CombatActionState Action;

        public float3 AimPoint;

        public float3 LookPoint;

        public MovementBody Shape;
        public bool IsGrounded;
        public bool IsStaggered;
        public bool IsDead;

        public bool IsAlert;
        public bool LooksWhileMoving;
        public bool IsSwimming;
        public float HorizontalSpeed;
        public ClimbState Climb;
        public bool IsHeld;
        public bool IsThrown;

        public HandReach FreeHandReach;
    }

    public sealed class MobHumanoidPose
    {
        private const float HALF = 0.5f;

        private readonly CreatureBody _body;
        private readonly CombatCatalog _combat;
        private readonly HumanoidPose _pose;
        private readonly HumanoidPoseDriver _driver;
        private readonly ushort _weaponId;
        private readonly bool _isBow;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly BonePlacement _bonePlacement;
        private readonly BowAim _bowAim;
        private readonly BowMotion _bowMotion;
        private readonly BowStringVisualFactory _bowStringVisualFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly ClimbHoldFinder _climbHoldFinder;
        private readonly ClimbHoldSeparator _climbHoldSeparator;
        private readonly ClimbLimbCycle _climbLimbCycle;
        private readonly ClimbPoseBones _climbPoseBones;
        private readonly ClimbPoseProgress _climbPoseProgress;
        private readonly ClimbTrackPhaseReader _climbTrackPhaseReader;
        private readonly ClimbTransition _climbTransition;
        private readonly CombatActionStateMachine _combatActionStateMachine;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;
        private readonly GripReachFactory _gripReachFactory;
        private readonly HandBonePicker _handBonePicker;
        private readonly HumanoidLayerOrderFactory _humanoidLayerOrderFactory;
        private readonly HumanoidLayerOrderValidator _humanoidLayerOrderValidator;
        private readonly LookDirection _lookDirection;
        private readonly MobActionInputReader _mobActionInputReader;
        private readonly MovementStep _movementStep;
        private readonly OverhangClearance _overhangClearance;
        private readonly PartTurn _partTurn;
        private readonly TorsoTurn _torsoTurn;
        private readonly WallFinder _wallFinder;
        private readonly WallGrip _wallGrip;
        private readonly ArmReachLimiter _armReachLimiter;
        private readonly BoneBlender _boneBlender;
        private readonly ClimbHoldBlender _climbHoldBlender;
        private readonly DodgePose _dodgePose;
        private readonly FootCadence _footCadence;
        private readonly FootGroundQuery _footGroundQuery;
        private readonly FootLegIndices _footLegIndices;
        private readonly FootMotion _footMotion;
        private readonly FootPairTargets _footPairTargets;
        private readonly FootReachLimit _footReachLimit;
        private readonly FootStepper _footStepper;
        private readonly FootTurnRules _footTurnRules;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly StepLayoutCalculator _stepLayoutCalculator;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly WallLimbReach _wallLimbReach;

        public MobHumanoidPose(CreatureBody body, MobWeaponVisual visual, CombatCatalog combat, ActionPresentationCatalog presentation, IWorld world,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency,
            BonePlacement bonePlacementDependency,
            BowAim bowAimDependency,
            BowMotion bowMotionDependency,
            BowStringVisualFactory bowStringVisualFactoryDependency,
            CharacterProportionCalculator characterProportionCalculatorDependency,
            ClimbHoldFinder climbHoldFinderDependency,
            ClimbHoldSeparator climbHoldSeparatorDependency,
            ClimbLimbCycle climbLimbCycleDependency,
            ClimbPoseBones climbPoseBonesDependency,
            ClimbPoseProgress climbPoseProgressDependency,
            ClimbTrackPhaseReader climbTrackPhaseReaderDependency,
            ClimbTransition climbTransitionDependency,
            CombatActionStateMachine combatActionStateMachineDependency,
            FootMotionMath footMotionMathDependency,
            FootReach footReachDependency,
            GripReachFactory gripReachFactoryDependency,
            HandBonePicker handBonePickerDependency,
            HumanoidLayerOrderFactory humanoidLayerOrderFactoryDependency,
            HumanoidLayerOrderValidator humanoidLayerOrderValidatorDependency,
            LookDirection lookDirectionDependency,
            MobActionInputReader mobActionInputReaderDependency,
            MovementStep movementStepDependency,
            OverhangClearance overhangClearanceDependency,
            PartTurn partTurnDependency,
            TorsoTurn torsoTurnDependency,
            WallFinder wallFinderDependency,
            WallGrip wallGripDependency,
            ArmReachLimiter armReachLimiterDependency,
            BoneBlender boneBlenderDependency,
            ClimbHoldBlender climbHoldBlenderDependency,
            DodgePose dodgePoseDependency,
            FootCadence footCadenceDependency,
            FootGroundQuery footGroundQueryDependency,
            FootLegIndices footLegIndicesDependency,
            FootMotion footMotionDependency,
            FootPairTargets footPairTargetsDependency,
            FootReachLimit footReachLimitDependency,
            FootStepper footStepperDependency,
            FootTurnRules footTurnRulesDependency,
            PairGroundProbe pairGroundProbeDependency,
            PoseTrackSampler poseTrackSamplerDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            PosePartGeometryFactory posePartGeometryFactoryDependency,
            WallLimbReach wallLimbReachDependency
        )
        {
            _posePartGeometryFactory = posePartGeometryFactoryDependency;
            _wallLimbReach = wallLimbReachDependency;
            _armReachLimiter = armReachLimiterDependency;
            _boneBlender = boneBlenderDependency;
            _climbHoldBlender = climbHoldBlenderDependency;
            _dodgePose = dodgePoseDependency;
            _footCadence = footCadenceDependency;
            _footGroundQuery = footGroundQueryDependency;
            _footLegIndices = footLegIndicesDependency;
            _footMotion = footMotionDependency;
            _footPairTargets = footPairTargetsDependency;
            _footReachLimit = footReachLimitDependency;
            _footStepper = footStepperDependency;
            _footTurnRules = footTurnRulesDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _poseTrackSampler = poseTrackSamplerDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _actionMotionFinder = actionMotionFinderDependency;
            _actionPoseTiming = actionPoseTimingDependency;
            _bonePlacement = bonePlacementDependency;
            _bowAim = bowAimDependency;
            _bowMotion = bowMotionDependency;
            _bowStringVisualFactory = bowStringVisualFactoryDependency;
            _characterProportionCalculator = characterProportionCalculatorDependency;
            _climbHoldFinder = climbHoldFinderDependency;
            _climbHoldSeparator = climbHoldSeparatorDependency;
            _climbLimbCycle = climbLimbCycleDependency;
            _climbPoseBones = climbPoseBonesDependency;
            _climbPoseProgress = climbPoseProgressDependency;
            _climbTrackPhaseReader = climbTrackPhaseReaderDependency;
            _climbTransition = climbTransitionDependency;
            _combatActionStateMachine = combatActionStateMachineDependency;
            _footMotionMath = footMotionMathDependency;
            _footReach = footReachDependency;
            _gripReachFactory = gripReachFactoryDependency;
            _handBonePicker = handBonePickerDependency;
            _humanoidLayerOrderFactory = humanoidLayerOrderFactoryDependency;
            _humanoidLayerOrderValidator = humanoidLayerOrderValidatorDependency;
            _lookDirection = lookDirectionDependency;
            _mobActionInputReader = mobActionInputReaderDependency;
            _movementStep = movementStepDependency;
            _overhangClearance = overhangClearanceDependency;
            _partTurn = partTurnDependency;
            _torsoTurn = torsoTurnDependency;
            _wallFinder = wallFinderDependency;
            _wallGrip = wallGripDependency;
            _body = body ?? throw new ArgumentNullException(nameof(body));
            _combat = combat;

            if (visual == null || visual.IsValid == false || body.Renderers.Count == 0)
                throw new ArgumentException("The humanoid weapon visual needs a weapon model and a body material.", nameof(visual));

            CharacterAnimationSettings animation = body.Species.Animation;
            WeaponAssembler weapons = new WeaponAssembler(visual.Weapons, body.Renderers[0].sharedMaterial,
                bonePlacementDependency: _bonePlacement,
                bowStringVisualFactoryDependency: _bowStringVisualFactory
            );
            _pose = new HumanoidPose(
                rig: body.Rig,
                weaponAssembler: weapons,
                gliderAssembler: null,
                combatCatalog: combat,
                presentationCatalog: presentation,
                settings: animation,
                renderParts: body.RenderParts,
                actionMotionFinderDependency: _actionMotionFinder,
                actionPoseTimingDependency: _actionPoseTiming,
                armReachLimiterDependency: _armReachLimiter,
                bonePlacementDependency: _bonePlacement,
                bowAimDependency: _bowAim,
                bowMotionDependency: _bowMotion,
                climbHoldBlenderDependency: _climbHoldBlender,
                climbHoldFinderDependency: _climbHoldFinder,
                climbHoldSeparatorDependency: _climbHoldSeparator,
                climbLimbCycleDependency: _climbLimbCycle,
                climbPoseBonesDependency: _climbPoseBones,
                climbPoseProgressDependency: _climbPoseProgress,
                climbTrackPhaseReaderDependency: _climbTrackPhaseReader,
                climbTransitionDependency: _climbTransition,
                dodgePoseDependency: _dodgePose,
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
                gripReachFactoryDependency: _gripReachFactory,
                handBonePickerDependency: _handBonePicker,
                humanoidLayerOrderFactoryDependency: _humanoidLayerOrderFactory,
                humanoidLayerOrderValidatorDependency: _humanoidLayerOrderValidator,
                lookDirectionDependency: _lookDirection,
                movementStepDependency: _movementStep,
                overhangClearanceDependency: _overhangClearance,
                pairGroundProbeDependency: _pairGroundProbe,
                partTurnDependency: _partTurn,
                poseTrackSamplerDependency: _poseTrackSampler,
                stepLayoutCalculatorDependency: _stepLayoutCalculator,
                torsoTurnDependency: _torsoTurn,
                wallFinderDependency: _wallFinder,
                wallGripDependency: _wallGrip,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                wallLimbReachDependency: _wallLimbReach
            );
            _driver = new HumanoidPoseDriver(world, animation,
                boneBlenderDependency: _boneBlender,
                characterProportionCalculatorDependency: _characterProportionCalculator,
                movementStepDependency: _movementStep
            );
            _weaponId = visual.Weapon.Id;
            _isBow = visual.IsBow;

            _pose.RefreshWeapon(_mobActionInputReader.ActionInputOf(_combatActionStateMachine.Idle, _weaponId, _isBow));
        }

        public HumanoidPose Pose => _pose;

        public Vector3 VisibleLaunchPoint
        {
            get
            {
                Transform left = _body.Rig.BoneOf(CreatureBone.LeftHand);
                Transform right = _body.Rig.BoneOf(CreatureBone.RightHand);

                return (left.position + right.position) * HALF;
            }
        }

        public Transform FreeHand => _body.Rig.BoneOf(_pose.FreeHand);

        public void Drive(in MobPoseFrame frame, in PoseClock clock)
        {
            _driver.Drive(_pose, InputOf(frame, clock));
        }

        public void Destroy()
        {
            _pose.Equipment.Destroy();
        }

        private float2 LookOf(float3 head, float3 lookPoint)
        {
            float3 direction = lookPoint - head;

            return new float2(_bowAim.YawOf(direction), _bowAim.PitchOf(direction));
        }

        private bool IsReady(in MobPoseFrame frame)
        {
            bool isActing = frame.Action.ActionId != (ushort)CombatActionId.None;

            return frame.IsAlert || isActing;
        }

        // Swimming can outlive the wall grab; both poses would compete for the hands.
        private HumanoidPoseInput InputOf(in MobPoseFrame frame, in PoseClock clock)
        {
            Transform rig = _body.Rig.transform;
            Transform head = _body.Rig.BoneOf(CreatureBone.Head);
            float3 headPosition = head != null ? (float3)head.position : (float3)rig.position;
            bool isClimbing = frame.Climb.Mode != ClimbMode.None;
            CombatActionDefinition action = _combat != null ? _combat.Definitions.ActionById(frame.Action.DefinitionId) : null;

            return new HumanoidPoseInput
            {
                Clock = clock,
                Action = _mobActionInputReader.ActionInputOf(frame.Action, _weaponId, _isBow, IsReady(frame)),
                RootPosition = rig.position,
                RootRotation = rig.rotation,
                NeedsOwnSmoothing = false,
                Look = LookOf(headPosition, frame.LookPoint),
                IsGrounded = frame.IsGrounded,
                IsSwimming = frame.IsSwimming && isClimbing == false,
                IsRunning = frame.HorizontalSpeed >= _body.Species.Animation.Body.RunSpeedWithoutIntent,
                HasOwnHeading = frame.LooksWhileMoving,
                Climb = frame.Climb,
                IsHeld = frame.IsHeld,
                IsThrown = frame.IsThrown,
                FreeHandReach = frame.FreeHandReach,
                Shape = frame.Shape,
                IsStaggered = frame.IsStaggered,
                IsDead = frame.IsDead,
                HasBowAim = _isBow,
                BowAimPoint = frame.AimPoint,
                BowProjectile = _mobActionInputReader.ProjectileOf(action)
            };
        }
    }
}

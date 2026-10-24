using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Shared.Combat.Aiming;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class CharacterView : ICombatantView
    {
        private const float BETWEEN_HANDS = 0.5f;

        private readonly CombatantRenderParts _renderParts = new CombatantRenderParts();
        private readonly Renderer[] _modelRenderers;
        private readonly CreatureRigView _rig;
        private readonly PlayerPresentationReader _reader;
        private readonly PlayerNetworkBridge _bridge;
        private readonly CharacterAppearanceBinding _appearance;
        private readonly CharacterActionPresentation _actions;

        private bool _isDestroyed;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly BodyZoneMeshes _bodyZoneMeshes;
        private readonly BonePlacement _bonePlacement;
        private readonly BowAim _bowAim;
        private readonly BowMotion _bowMotion;
        private readonly CharacterRigConstants _characterRigConstants;
        private readonly ClimbHoldFinder _climbHoldFinder;
        private readonly ClimbHoldSeparator _climbHoldSeparator;
        private readonly ClimbLimbCycle _climbLimbCycle;
        private readonly ClimbPoseBones _climbPoseBones;
        private readonly ClimbPoseProgress _climbPoseProgress;
        private readonly ClimbTrackPhaseReader _climbTrackPhaseReader;
        private readonly ClimbTransition _climbTransition;
        private readonly CombatantHeadTop _combatantHeadTop;
        private readonly CombatantTorsoBone _combatantTorsoBone;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;
        private readonly GripReachFactory _gripReachFactory;
        private readonly HandBonePicker _handBonePicker;
        private readonly HumanoidLayerOrderFactory _humanoidLayerOrderFactory;
        private readonly HumanoidLayerOrderValidator _humanoidLayerOrderValidator;
        private readonly LookDirection _lookDirection;
        private readonly MovementStep _movementStep;
        private readonly OverhangClearance _overhangClearance;
        private readonly PartTurn _partTurn;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly TorsoTurn _torsoTurn;
        private readonly VisibleActionDefinitionFinder _visibleActionDefinitionFinder;
        private readonly WallFinder _wallFinder;
        private readonly WallGrip _wallGrip;
        private readonly ArmReachLimiter _armReachLimiter;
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

        public CharacterView(
            CreatureRigView rig,
            PlayerPresentationReader reader,
            PlayerNetworkBridge bridge,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            CharacterAnimationSettings settings,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency,
            BodyZoneMeshes bodyZoneMeshesDependency,
            BonePlacement bonePlacementDependency,
            BowAim bowAimDependency,
            BowMotion bowMotionDependency,
            CharacterRigConstants characterRigConstantsDependency,
            ClimbHoldFinder climbHoldFinderDependency,
            ClimbHoldSeparator climbHoldSeparatorDependency,
            ClimbLimbCycle climbLimbCycleDependency,
            ClimbPoseBones climbPoseBonesDependency,
            ClimbPoseProgress climbPoseProgressDependency,
            ClimbTrackPhaseReader climbTrackPhaseReaderDependency,
            ClimbTransition climbTransitionDependency,
            CombatantHeadTop combatantHeadTopDependency,
            CombatantTorsoBone combatantTorsoBoneDependency,
            FootMotionMath footMotionMathDependency,
            FootReach footReachDependency,
            GripReachFactory gripReachFactoryDependency,
            HandBonePicker handBonePickerDependency,
            HumanoidLayerOrderFactory humanoidLayerOrderFactoryDependency,
            HumanoidLayerOrderValidator humanoidLayerOrderValidatorDependency,
            LookDirection lookDirectionDependency,
            MovementStep movementStepDependency,
            OverhangClearance overhangClearanceDependency,
            PartTurn partTurnDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency,
            TorsoTurn torsoTurnDependency,
            VisibleActionDefinitionFinder visibleActionDefinitionFinderDependency,
            WallFinder wallFinderDependency,
            WallGrip wallGripDependency,
            ArmReachLimiter armReachLimiterDependency,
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
            _bodyZoneMeshes = bodyZoneMeshesDependency;
            _bonePlacement = bonePlacementDependency;
            _bowAim = bowAimDependency;
            _bowMotion = bowMotionDependency;
            _characterRigConstants = characterRigConstantsDependency;
            _climbHoldFinder = climbHoldFinderDependency;
            _climbHoldSeparator = climbHoldSeparatorDependency;
            _climbLimbCycle = climbLimbCycleDependency;
            _climbPoseBones = climbPoseBonesDependency;
            _climbPoseProgress = climbPoseProgressDependency;
            _climbTrackPhaseReader = climbTrackPhaseReaderDependency;
            _climbTransition = climbTransitionDependency;
            _combatantHeadTop = combatantHeadTopDependency;
            _combatantTorsoBone = combatantTorsoBoneDependency;
            _footMotionMath = footMotionMathDependency;
            _footReach = footReachDependency;
            _gripReachFactory = gripReachFactoryDependency;
            _handBonePicker = handBonePickerDependency;
            _humanoidLayerOrderFactory = humanoidLayerOrderFactoryDependency;
            _humanoidLayerOrderValidator = humanoidLayerOrderValidatorDependency;
            _lookDirection = lookDirectionDependency;
            _movementStep = movementStepDependency;
            _overhangClearance = overhangClearanceDependency;
            _partTurn = partTurnDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
            _torsoTurn = torsoTurnDependency;
            _visibleActionDefinitionFinder = visibleActionDefinitionFinderDependency;
            _wallFinder = wallFinderDependency;
            _wallGrip = wallGripDependency;
            _rig = rig;
            _reader = reader;
            _bridge = bridge;
            _modelRenderers = rig != null ? rig.GetComponentsInChildren<Renderer>(true) : new Renderer[0];

            foreach (Renderer renderer in _modelRenderers)
                _renderParts.Add(renderer, RenderPartKind.Model);

            _appearance = new CharacterAppearanceBinding(rig: rig, assembler: assembler,
                renderParts: _renderParts,
                characterRigConstantsDependency: _characterRigConstants
            );
            HumanoidPose pose = new HumanoidPose(rig: rig,
                weaponAssembler: weaponAssembler, gliderAssembler: gliderAssembler,
                combatCatalog: combatCatalog, presentationCatalog: presentationCatalog, settings: settings,
                renderParts: _renderParts,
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
            _actions = new CharacterActionPresentation(reader, bridge != null ? bridge.transform : null, combatCatalog, pose,
                bowAimDependency: _bowAim,
                visibleActionDefinitionFinderDependency: _visibleActionDefinitionFinder
            );
        }

        public bool ExistsInScene => _isDestroyed == false && _rig != null && _bridge != null;

        public bool IsReady => ExistsInScene && _reader.IsReady;

        public CreatureRigView Rig => _rig;

        public CombatantRenderParts RenderParts => _renderParts;

        public HumanoidPose Pose => _actions.Pose;

        public ClimbState Climb => ExistsInScene ? _reader.Climb : default(ClimbState);

        public GlideState Glide => ExistsInScene ? _reader.Glide : default(GlideState);

        public float2 Look => ExistsInScene ? _reader.Look : float2.zero;

        public bool IsOwner => ExistsInScene && _reader.IsOwner;
        public uint NetworkId => ExistsInScene ? _reader.NetworkId : 0u;

        public float3 FeetPosition => ExistsInScene ? (float3)_bridge.transform.position : float3.zero;

        public float3 VisibleFeetPosition => ExistsInScene ? (float3)_rig.transform.position : float3.zero;

        public Transform VisibleBody => ExistsInScene ? _rig.transform : null;

        public Transform HeadBone => ExistsInScene ? _rig.BoneOf(CreatureBone.Head) : null;

        public Transform TorsoBone => ExistsInScene ? _combatantTorsoBone.Of(_rig) : null;

        public Vector3 VisibleHeadTop
        {
            get
            {
                Vector3 fallback = (Vector3)VisibleFeetPosition + Vector3.up * Shape.Height;
                Transform head = ExistsInScene ? _rig.BoneOf(CreatureBone.Head) : null;

                return _combatantHeadTop.Of(head, _renderParts.BodyRenderers, fallback);
            }
        }

        public Vector3 VisibleLaunchPoint
        {
            get
            {
                Vector3 chest = _projectileLaunchPoint.AtChestOf(VisibleFeetPosition, Shape.Height);
                Transform rightHand = ExistsInScene ? _rig.BoneOf(CreatureBone.RightHand) : null;

                if (rightHand == null)
                    return chest;

                Transform leftHand = _rig.BoneOf(CreatureBone.LeftHand);
                bool isNockedArrow = _actions.IsShootingBow() && leftHand != null;

                return isNockedArrow
                    ? Vector3.Lerp(leftHand.position, rightHand.position, BETWEEN_HANDS)
                    : rightHand.position;
            }
        }

        public ushort EquippedWeaponId => ExistsInScene ? _reader.EquippedWeaponId : (ushort)0;

        public float DodgeYaw => ExistsInScene ? _reader.DodgeYaw : 0f;

        public bool IsGrounded => ExistsInScene && _reader.IsGrounded;

        public bool IsSwimming => ExistsInScene && _reader.IsSwimming;

        public float3 StepUpDirection => ExistsInScene ? _reader.StepUpDirection : float3.zero;

        public MovementBody Shape => ExistsInScene ? _reader.Shape : default(MovementBody);

        public bool IsCombatMode(uint tick)
        {
            return ExistsInScene && _reader.IsInCombatMode(tick);
        }

        public bool IsDodging(uint tick)
        {
            return ExistsInScene && _reader.IsDodging(tick);
        }

        public bool TryGetCombatAction(out ushort actionId, out byte phaseIndex, out byte comboIndex, out float lockedYaw)
        {
            if (ExistsInScene)
                return _reader.TryGetCombatAction(out actionId, out phaseIndex, out comboIndex, out lockedYaw);

            actionId = 0;
            phaseIndex = 0;
            comboIndex = 0;
            lockedYaw = 0f;

            return false;
        }

        public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
        {
            if (ExistsInScene)
                return _actions.TryGetVisibleActionDefinition(out action, out definition);

            action = default(VisibleCombatAction);
            definition = null;

            return false;
        }

        public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;

            Transform boneTransform = ExistsInScene ? _rig.BoneOf(bone) : null;

            if (boneTransform == null)
                return false;

            rotation = _rig.transform.rotation;
            position = boneTransform.position + rotation * offset;

            return true;
        }

        public void ApplyHitStop(float now, float durationSeconds)
        {
            Pose.HitReaction.ApplyHitStop(now, durationSeconds);
        }

        public bool IsHitStopped(float now)
        {
            return Pose.HitReaction.IsHitStopped(now);
        }

        public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
        {
            if (ExistsInScene)
                _bodyZoneMeshes.AddTo(zone, _rig, _renderParts.BodyRenderers, meshes);
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            Pose.HitReaction.StartWithFlash(direction, now, settings);
        }

        public void ApplyPushReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            Pose.HitReaction.StartWithoutFlash(direction, now, settings);
        }

        public bool TryGetDamageReaction(float now, out Vector3 direction, out float leanDegrees)
        {
            return Pose.HitReaction.TryGetLean(now, out direction, out leanDegrees);
        }

        public HumanoidPoseInput ReadPoseInput(in PoseClock clock, IWorld world, CombatContentState combatContent)
        {
            Transform root = _bridge.transform;

            HumanoidPoseInput input = new HumanoidPoseInput
            {
                Clock = clock,
                Action = _actions.ReadActionInput(clock.Tick),
                RootPosition = root.position,
                RootRotation = root.rotation,
                NeedsOwnSmoothing = _bridge.NeedsOwnSmoothing,
                Look = Look,
                IsGrounded = IsGrounded,
                IsSwimming = IsSwimming,
                StepUpDirection = StepUpDirection,
                Climb = Climb,
                Glide = Glide,
                Shape = Shape
            };

            input.HasBowAim = _actions.TryReadBowAim(world, combatContent, input.Action, out input.BowAimPoint, out input.BowProjectile);

            return input;
        }

        public void Update(uint tick)
        {
            if (IsReady == false)
                return;

            _appearance.Refresh(_reader.Shape, _reader.Appearance);
            _actions.Refresh(tick, _appearance, Time.unscaledTime);
            _appearance.FitTorso();
        }

        public void Destroy()
        {
            _isDestroyed = true;
            _actions.Destroy();
            _appearance.Destroy();

            foreach (Renderer renderer in _modelRenderers)
                _renderParts.Remove(renderer);
        }
    }
}

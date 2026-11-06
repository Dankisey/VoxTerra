using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.BodyThrow;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Aiming;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class MobView : ICombatantView
    {
        private const float NO_FLASH = 0f;
        private const ushort NO_SPECIES = 0;
        private const uint NO_NETWORK_ID = 0u;

        private readonly CombatantRenderParts _renderParts = new CombatantRenderParts();
        private readonly EntityReplicator _replicator;
        private readonly GameContext _game;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly MobAttackPoser _attackPoser;
        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;
        private readonly IWorld _world;
        private readonly MobNetworkBridge _bridge;
        private readonly RigSmoothing _smoothing = new RigSmoothing();
        private readonly StepUpSmoothing _creatureStepUp;
        private readonly HeldBodyPlacement _heldPlacement;

        private MobView _bodyInHand;
        private readonly CharacterHitReaction _hitReaction = new CharacterHitReaction();
        private readonly MaterialPropertyBlock _properties = new MaterialPropertyBlock();
        private readonly List<string> _errors = new List<string>();

        private CreatureBody _body;
        private MobHumanoidPose _humanoid;
        private MobStatusPresentation _statusPresentation;
        private bool _hasFailedToAssemble;
        private bool _hasAppliedFlash;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly BodyZoneMeshes _bodyZoneMeshes;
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
        private readonly CombatantHeadTop _combatantHeadTop;
        private readonly CombatantTorsoBone _combatantTorsoBone;
        private readonly CreaturePoser _creaturePoser;
        private readonly CreatureSpeciesValidator _creatureSpeciesValidator;
        private readonly DamageFlashPainter _damageFlashPainter;
        private readonly FootMotionMath _footMotionMath;
        private readonly FootReach _footReach;
        private readonly GripReachFactory _gripReachFactory;
        private readonly HandBonePicker _handBonePicker;
        private readonly HeldBodyReach _heldBodyReach;
        private readonly HumanoidLayerOrderFactory _humanoidLayerOrderFactory;
        private readonly HumanoidLayerOrderValidator _humanoidLayerOrderValidator;
        private readonly LookDirection _lookDirection;
        private readonly MobActionInputReader _mobActionInputReader;
        private readonly MovementStep _movementStep;
        private readonly OverhangClearance _overhangClearance;
        private readonly PartTurn _partTurn;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly StaggerPresentationRules _staggerPresentationRules;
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
        private readonly SeededFraction _seededFraction;
        private readonly StepLayoutCalculator _stepLayoutCalculator;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly WallLimbReach _wallLimbReach;

        public MobView(
            EntityReplicator replicator,
            GameContext game,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            MobAttackPoser attackPoser,
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            IWorld world,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency,
            BodyZoneMeshes bodyZoneMeshesDependency,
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
            CombatantHeadTop combatantHeadTopDependency,
            CombatantTorsoBone combatantTorsoBoneDependency,
            CreaturePoser creaturePoserDependency,
            CreatureSpeciesValidator creatureSpeciesValidatorDependency,
            DamageFlashPainter damageFlashPainterDependency,
            FootMotionMath footMotionMathDependency,
            FootReach footReachDependency,
            GripReachFactory gripReachFactoryDependency,
            HandBonePicker handBonePickerDependency,
            HeldBodyReach heldBodyReachDependency,
            HumanoidLayerOrderFactory humanoidLayerOrderFactoryDependency,
            HumanoidLayerOrderValidator humanoidLayerOrderValidatorDependency,
            LookDirection lookDirectionDependency,
            MobActionInputReader mobActionInputReaderDependency,
            MovementStep movementStepDependency,
            OverhangClearance overhangClearanceDependency,
            PartTurn partTurnDependency,
            ProjectileLaunchPoint projectileLaunchPointDependency,
            StaggerPresentationRules staggerPresentationRulesDependency,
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
            SeededFraction seededFractionDependency,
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
            _seededFraction = seededFractionDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _actionMotionFinder = actionMotionFinderDependency;
            _actionPoseTiming = actionPoseTimingDependency;
            _bodyZoneMeshes = bodyZoneMeshesDependency;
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
            _combatantHeadTop = combatantHeadTopDependency;
            _combatantTorsoBone = combatantTorsoBoneDependency;
            _creaturePoser = creaturePoserDependency;
            _creatureSpeciesValidator = creatureSpeciesValidatorDependency;
            _damageFlashPainter = damageFlashPainterDependency;
            _footMotionMath = footMotionMathDependency;
            _creatureStepUp = new StepUpSmoothing(_footMotionMath);
            _footReach = footReachDependency;
            _gripReachFactory = gripReachFactoryDependency;
            _handBonePicker = handBonePickerDependency;
            _heldBodyReach = heldBodyReachDependency;
            _humanoidLayerOrderFactory = humanoidLayerOrderFactoryDependency;
            _humanoidLayerOrderValidator = humanoidLayerOrderValidatorDependency;
            _lookDirection = lookDirectionDependency;
            _mobActionInputReader = mobActionInputReaderDependency;
            _movementStep = movementStepDependency;
            _overhangClearance = overhangClearanceDependency;
            _partTurn = partTurnDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
            _staggerPresentationRules = staggerPresentationRulesDependency;
            _torsoTurn = torsoTurnDependency;
            _wallFinder = wallFinderDependency;
            _wallGrip = wallGripDependency;
            _heldPlacement = new HeldBodyPlacement(heldBodyReachDependency: _heldBodyReach);
            _replicator = replicator;
            _bridge = replicator.GetComponent<MobNetworkBridge>();
            _game = game;
            _catalog = catalog;
            _assembler = assembler;
            _attackPoser = attackPoser;
            _combat = combat;
            _presentation = presentation;
            _world = world;
        }

        public bool ExistsInScene => _replicator != null;
        public CombatantRenderParts RenderParts => _renderParts;

        public uint NetworkId => ExistsInScene ? _replicator.NetworkId : NO_NETWORK_ID;

        public bool IsOwner => false;

        public float3 FeetPosition => ExistsInScene ? (float3)_replicator.transform.position : float3.zero;

        public float3 VisibleFeetPosition => FeetPosition;

        public Transform VisibleBody
        {
            get
            {
                bool hasBody = _body != null && _body.Root != null;

                return hasBody ? _body.Root.transform : null;
            }
        }

        public Transform HeadBone => _body?.Rig.BoneOf(CreatureBone.Head);

        public Transform FreeHand => _humanoid?.FreeHand;

        public Transform TorsoBone => _body != null ? _combatantTorsoBone.Of(_body.Rig) : null;

        public Vector3 VisibleHeadTop
        {
            get
            {
                Vector3 fallback = (Vector3)VisibleFeetPosition + Vector3.up * Shape.Height;
                Transform head = _body?.Rig.BoneOf(CreatureBone.Head);

                return _combatantHeadTop.Of(head, _renderParts.BodyRenderers, fallback);
            }
        }

        public Vector3 VisibleLaunchPoint => _humanoid != null
            ? _humanoid.VisibleLaunchPoint
            : (Vector3)_projectileLaunchPoint.AtChestOf(VisibleFeetPosition, Shape.Height);

        public MovementBody Shape
        {
            get
            {
                GameEntity mob = Entity;
                bool hasShape = mob != null && mob.hasCapsuleShape;

                if (hasShape == false)
                    return default(MovementBody);

                return new MovementBody
                {
                    Radius = mob.capsuleShape.Radius,
                    Height = mob.capsuleShape.Height
                };
            }
        }

        private CharacterHitReaction HitReaction => _humanoid != null ? _humanoid.Pose.HitReaction : _hitReaction;

        private GameEntity Entity
        {
            get
            {
                uint networkId = NetworkId;
                GameEntity entity = networkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(networkId);
                bool isLive = entity != null && entity.isEnabled;

                return isLive ? entity : null;
            }
        }

        public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
        {
            action = default(VisibleCombatAction);
            definition = null;
            GameEntity mob = ExistsInScene ? Entity : null;
            bool hasAction = mob != null && mob.hasCombatActionState && mob.combatActionState.Value.ActionId != (ushort)CombatActionId.None;

            if (hasAction == false || _combat == null)
                return false;

            CombatActionState state = mob.combatActionState.Value;
            action = new VisibleCombatAction(
                state.ActionId,
                state.ComboIndex,
                state.ActionInstanceId,
                state.ActionStartedAtTick,
                true,
                state.PhaseIndex,
                state.PhaseStartedAtTick,
                state.PhaseEndsAtTick
            );
            definition = _combat.Definitions.ActionById(state.DefinitionId);

            return definition != null;
        }

        public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            Transform boneTransform = _body?.Rig.BoneOf(bone);

            if (boneTransform == null)
                return false;

            rotation = _body.Rig.transform.rotation;
            position = boneTransform.position + rotation * offset;

            return true;
        }

        public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes)
        {
            if (_body != null)
                _bodyZoneMeshes.AddTo(zone, _body.Rig, _renderParts.BodyRenderers, meshes);
        }

        public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings)
        {
            HitReaction.StartWithFlash(direction, now, settings);
        }

        public void Update(float deltaTime, uint tick, float alpha)
        {
            MobView bodyInHand = _bodyInHand;
            _bodyInHand = null;
            GameEntity mob = ExistsInScene ? Entity : null;

            if (mob == null)
            {
                _statusPresentation?.Hide();

                return;
            }

            AssembleBodyIfMissing(mob);

            if (_body == null)
                return;

            if (_humanoid != null)
            {
                AnimateHumanoid(mob, bodyInHand, deltaTime, tick, alpha);
            }
            else if (mob.isDead)
            {
                StopSmoothing();
                _body.ResetStaggerPose();
            }
            else
            {
                Animate(mob, deltaTime, tick, alpha);
            }

            ApplyFlash(Time.unscaledTime);
        }

        public bool TryGetHolderNetworkId(out uint holderNetworkId)
        {
            GameEntity mob = ExistsInScene ? Entity : null;
            bool isHeld = mob != null && mob.hasHeldBody;
            holderNetworkId = isHeld ? mob.heldBody.HolderNetworkId : NO_NETWORK_ID;

            return isHeld;
        }

        public void ReachFor(MobView body)
        {
            _bodyInHand = body;
        }

        public void HangOnHolderHand(MobView holder, uint tick, float deltaTime)
        {
            GameEntity mob = ExistsInScene ? Entity : null;

            if (mob == null || _body == null || _humanoid == null)
                return;

            CharacterCarriedPoseSettings settings = _body.Species.Animation.Body.CarriedPose;
            Transform root = _body.Root.transform;
            Transform hand = holder?.FreeHand;
            bool isOnHand = mob.hasHeldBody && mob.isDead == false && hand != null && IsGrabbedAt(mob.heldBody, tick);

            if (isOnHand == false)
            {
                _heldPlacement.LeaveHand(root, deltaTime, settings);

                return;
            }

            _heldPlacement.HangOnHand(root, hand, holder.VisibleBody.rotation, _body.Rig.ArmatureScale, settings);
        }

        public void UpdateStatusPresentation(uint tick, float deltaTime)
        {
            if (_body == null)
                return;

            GameEntity mob = ExistsInScene ? Entity : null;
            Vector3 feet = _body.Root.transform.position;
            _statusPresentation?.Update(mob, tick, deltaTime, feet, Shape.Height, Shape.Radius);
        }

        public void Destroy()
        {
            _statusPresentation?.Destroy();
            _statusPresentation = null;
            _heldPlacement.Reset();
            _humanoid?.Destroy();
            _humanoid = null;
            _body?.Destroy();
            _body = null;
        }

        private void AssembleBodyIfMissing(GameEntity mob)
        {
            ushort speciesId = mob.hasMobSpeciesId ? mob.mobSpeciesId.Value : NO_SPECIES;
            bool canAssemble = _body == null && _hasFailedToAssemble == false && speciesId != NO_SPECIES;

            if (canAssemble == false)
                return;

            if (_catalog.TryGetBody(speciesId, out CreatureSpecies species) == false || IsAssemblable(species) == false)
            {
                _hasFailedToAssemble = true;
                Debug.LogError("Creature species " + speciesId + " has no body in the mob visual catalog, or its body cannot be assembled.");

                return;
            }

            Transform root = _replicator.transform;
            _body = _assembler.Assemble(species, root.position, root.rotation, _renderParts);
            _body.Root.transform.SetParent(root, false);
            _body.Root.transform.localPosition = Vector3.zero;
            _body.Root.transform.localRotation = Quaternion.identity;
            _statusPresentation = new MobStatusPresentation(_body.Renderers, _catalog, speciesId, seededFractionDependency: _seededFraction);

            if (_catalog.TryGetWeapon(speciesId, out MobWeaponVisual weapon))
            {
                if (weapon.IsValid == false)
                    Debug.LogError("Creature species " + speciesId + " has no valid visual weapon.");
                else
                    _humanoid = new MobHumanoidPose(_body, weapon, _combat, _presentation, _world,
                        actionMotionFinderDependency: _actionMotionFinder,
                        actionPoseTimingDependency: _actionPoseTiming,
                        bonePlacementDependency: _bonePlacement,
                        bowAimDependency: _bowAim,
                        bowMotionDependency: _bowMotion,
                        bowStringVisualFactoryDependency: _bowStringVisualFactory,
                        characterProportionCalculatorDependency: _characterProportionCalculator,
                        climbHoldFinderDependency: _climbHoldFinder,
                        climbHoldSeparatorDependency: _climbHoldSeparator,
                        climbLimbCycleDependency: _climbLimbCycle,
                        climbPoseBonesDependency: _climbPoseBones,
                        climbPoseProgressDependency: _climbPoseProgress,
                        climbTrackPhaseReaderDependency: _climbTrackPhaseReader,
                        climbTransitionDependency: _climbTransition,
                        combatActionStateMachineDependency: _combatActionStateMachine,
                        footMotionMathDependency: _footMotionMath,
                        footReachDependency: _footReach,
                        gripReachFactoryDependency: _gripReachFactory,
                        handBonePickerDependency: _handBonePicker,
                        humanoidLayerOrderFactoryDependency: _humanoidLayerOrderFactory,
                        humanoidLayerOrderValidatorDependency: _humanoidLayerOrderValidator,
                        lookDirectionDependency: _lookDirection,
                        mobActionInputReaderDependency: _mobActionInputReader,
                        movementStepDependency: _movementStep,
                        overhangClearanceDependency: _overhangClearance,
                        partTurnDependency: _partTurn,
                        torsoTurnDependency: _torsoTurn,
                        wallFinderDependency: _wallFinder,
                        wallGripDependency: _wallGrip,
                        armReachLimiterDependency: _armReachLimiter,
                        boneBlenderDependency: _boneBlender,
                        climbHoldBlenderDependency: _climbHoldBlender,
                        dodgePoseDependency: _dodgePose,
                        footCadenceDependency: _footCadence,
                        footGroundQueryDependency: _footGroundQuery,
                        footLegIndicesDependency: _footLegIndices,
                        footMotionDependency: _footMotion,
                        footPairTargetsDependency: _footPairTargets,
                        footReachLimitDependency: _footReachLimit,
                        footStepperDependency: _footStepper,
                        footTurnRulesDependency: _footTurnRules,
                        pairGroundProbeDependency: _pairGroundProbe,
                        poseTrackSamplerDependency: _poseTrackSampler,
                        stepLayoutCalculatorDependency: _stepLayoutCalculator,
                        posePartGeometryFactoryDependency: _posePartGeometryFactory,
                        wallLimbReachDependency: _wallLimbReach
                    );
            }
        }

        // Preserve the attack lunge when replacing the body pose with host smoothing.
        private void SmoothBody(uint tick, float alpha)
        {
            if (_bridge == null || _bridge.NeedsOwnSmoothing == false)
            {
                _smoothing.Reset();

                return;
            }

            Transform root = _replicator.transform;
            Vector3 lunge = _body.Root.transform.localPosition;
            _smoothing.Sample(tick, root.position, root.rotation);

            quaternion rotation = _smoothing.RotationAt(alpha);
            float3 position = _smoothing.PositionAt(alpha) + math.mul(rotation, (float3)lunge);
            _body.Root.transform.SetPositionAndRotation(position, rotation);
        }

        private void ShowCreatureStepUp(GameEntity mob, float deltaTime)
        {
            const float NORMAL_SCALE = 1f;

            Transform root = _body.Root.transform;
            bool isClimbing = mob.hasClimb && mob.climb.Value.Mode != ClimbMode.None;
            bool isOnSupport = mob.isGrounded && isClimbing == false && mob.isSwimming == false;
            _creatureStepUp.Advance(root.position, isOnSupport, NORMAL_SCALE, deltaTime, _body.Species.Animation.Body);
            root.position -= Vector3.up * _creatureStepUp.Drop;
        }

        private void StopSmoothing()
        {
            _smoothing.Reset();
            _body.Root.transform.localPosition = Vector3.zero;
        }

        private bool IsAssemblable(CreatureSpecies species)
        {
            _errors.Clear();

            return _creatureSpeciesValidator.TryValidate(species, _errors);
        }

        private void Animate(GameEntity mob, float deltaTime, uint tick, float alpha)
        {
            CombatActionState action = mob.hasCombatActionState
                ? mob.combatActionState.Value
                : _combatActionStateMachine.Idle;
            CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;
            _body.IsPerformingAction = action.ActionId != (ushort)CombatActionId.None && phase != CombatActionPhase.Neutral;

            _attackPoser.Advance(_body, action.DefinitionId, phase, action.PhaseStartedAtTick, deltaTime);

            SmoothBody(tick, alpha);
            ShowCreatureStepUp(mob, deltaTime);

            bool isGrounded = mob.isGrounded;
            bool isStaggered = _staggerPresentationRules.IsActiveAt(mob, _replicator.TimeManager.Tick);

            _body.IsFlightRequested = _body.HasWings && isStaggered == false;
            PoseClock clock = new PoseClock(tick, alpha, deltaTime, Time.unscaledTime);
            _creaturePoser.Pose(_body, isGrounded, clock, _world, isStaggered, _body.Species.Animation.Body.HeadStagger, mob.isSwimming);
        }

        private void AnimateHumanoid(GameEntity mob, MobView bodyInHand, float deltaTime, uint tick, float alpha)
        {
            CombatActionState action = mob.hasCombatActionState
                ? mob.combatActionState.Value
                : _combatActionStateMachine.Idle;

            if (mob.isDead)
            {
                StopSmoothing();
            }
            else
            {
                // Clear the previous smoothing offset before it can be mistaken for an attack lunge.
                CombatActionPhase phase = (CombatActionPhase)action.PhaseIndex;
                _attackPoser.Advance(_body, action.DefinitionId, phase, action.PhaseStartedAtTick, deltaTime);
                SmoothBody(tick, alpha);
            }

            float3 aimPoint = AimPointOf(mob);
            MobPoseFrame frame = new MobPoseFrame
            {
                Action = action,
                AimPoint = aimPoint,
                LookPoint = LookPointOf(mob, aimPoint),
                Shape = Shape,
                IsGrounded = mob.isGrounded,
                IsStaggered = _staggerPresentationRules.IsActiveAt(mob, _replicator.TimeManager.Tick),
                IsDead = mob.isDead,
                IsSwimming = mob.isSwimming,
                HorizontalSpeed = HorizontalSpeedOf(mob),
                IsAlert = mob.isMobAlert,
                LooksWhileMoving = mob.isMobLooksWhileMoving,
                Climb = mob.hasClimb ? mob.climb.Value : default(ClimbState),
                IsHeld = mob.hasHeldBody && IsGrabbedAt(mob.heldBody, tick),
                IsThrown = mob.hasThrownBody,
                FreeHandReach = FreeHandReachOf(mob, bodyInHand, action, tick, alpha)
            };
            PoseClock clock = new PoseClock(tick, alpha, deltaTime, Time.unscaledTime);

            _humanoid.Drive(frame, clock);
            _body.FitTorso();
        }

        private float HorizontalSpeedOf(GameEntity mob)
        {
            float3 velocity = mob.hasVelocity ? mob.velocity.Value : float3.zero;

            return math.length(new float2(velocity.x, velocity.z));
        }

        // Use the server holding point so the hand meets the body where pickup starts.
        private HandReach FreeHandReachOf(GameEntity mob, MobView bodyInHand, in CombatActionState action, uint tick, float alpha)
        {
            GameEntity body = bodyInHand != null && bodyInHand.ExistsInScene ? bodyInHand.Entity : null;
            bool canReach = mob.isDead == false && body != null && body.hasHeldBody && body.isDead == false && bodyInHand._body != null;

            if (canReach == false)
                return default(HandReach);

            HeldBodyComponent held = body.heldBody;
            CharacterCarriedPoseSettings settings = bodyInHand._body.Species.Animation.Body.CarriedPose;
            float bodyScale = bodyInHand._body.Rig.ArmatureScale;
            Vector3 scruff = _heldBodyReach.ScruffOf(held.GrabbedFrom, VisibleBody.rotation, bodyScale, settings);
            float share = _heldBodyReach.ReachShareOf(held, action.ActionStartedAtTick, tick, alpha);

            return new HandReach(scruff, share);
        }

        private bool IsGrabbedAt(HeldBodyComponent held, uint tick)
        {
            int ticksSinceGrab = (int)(tick - held.GrabbedAtTick);

            return ticksSinceGrab >= 0;
        }

        private float3 AimPointOf(GameEntity mob)
        {
            const float FALLBACK_AIM_DISTANCE = 16f;

            if (mob.hasMobAimPoint)
                return mob.mobAimPoint.Value;

            float3 chest = _projectileLaunchPoint.AtChestOf(FeetPosition, Shape.Height);

            return chest + (float3)_body.Root.transform.forward * FALLBACK_AIM_DISTANCE;
        }

        private float3 LookPointOf(GameEntity mob, float3 aimPoint)
        {
            const float FACE_HEIGHT_SHARE = 0.85f;

            if (mob.hasMobAimPoint == false)
                return aimPoint;

            uint targetNetworkId = mob.mobAimPoint.TargetNetworkId;
            GameEntity target = targetNetworkId == NO_NETWORK_ID ? null : _game.GetEntityWithNetworkId(targetNetworkId);
            bool canSeeTarget = target != null && target.hasPosition && target.hasCapsuleShape;

            if (canSeeTarget == false)
                return aimPoint;

            float faceHeight = target.capsuleShape.Height * FACE_HEIGHT_SHARE;

            return target.position.Value + new float3(0f, faceHeight, 0f);
        }

        private void ApplyFlash(float now)
        {
            CharacterHitReaction hitReaction = HitReaction;

            if (hitReaction.TryGetFlash(now, out float weight))
            {
                _damageFlashPainter.Paint(_body.Renderers, _properties, hitReaction.FlashColor, weight);
                _hasAppliedFlash = weight > NO_FLASH;

                return;
            }

            if (_hasAppliedFlash == false)
                return;

            _damageFlashPainter.Paint(_body.Renderers, _properties, hitReaction.FlashColor, NO_FLASH);
            _hasAppliedFlash = false;
        }
    }
}

using System;
using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using Zenject;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Client.Presentation.Characters
{
    public sealed class CharacterViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        private readonly Zenject.DiContainer _container;
        private readonly ActionMotionFinder _actionMotionFinder;
        private readonly ActionPoseTiming _actionPoseTiming;
        private readonly BodyZoneMeshes _bodyZoneMeshes;
        private readonly BonePlacement _bonePlacement;
        private readonly BowAim _bowAim;
        private readonly BowMotion _bowMotion;
        private readonly CharacterCapabilityRules _characterCapabilityRules;
        private readonly CharacterRigConstants _characterRigConstants;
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
        private readonly CombatModeRules _combatModeRules;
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
        private readonly PlayerEntityStateCopier _playerEntityStateCopier;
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
        public event Action<CharacterView> Removed;

        private readonly NetworkManager _network;
        private readonly CharacterAssembler _assembler;
        private readonly WeaponAssembler _weaponAssembler;
        private readonly GliderWingAssembler _gliderAssembler;
        private readonly CharacterAnimationSettings _settings;
        private readonly CombatCatalog _combatCatalog;
        private readonly ActionPresentationCatalog _presentationCatalog;
        private readonly IWorld _world;
        private readonly GameContext _game;
        private readonly SpawnedObjectTracker<CharacterView> _views;

        public CharacterViewRegistry(
            NetworkManager network,
            CharacterAssembler assembler,
            WeaponAssembler weaponAssembler,
            GliderWingAssembler gliderAssembler,
            CharacterAnimationSettings settings,
            CombatCatalog combatCatalog,
            ActionPresentationCatalog presentationCatalog,
            IWorld world,
            Contexts contexts,
            ActionMotionFinder actionMotionFinderDependency,
            ActionPoseTiming actionPoseTimingDependency,
            BodyZoneMeshes bodyZoneMeshesDependency,
            BonePlacement bonePlacementDependency,
            BowAim bowAimDependency,
            BowMotion bowMotionDependency,
            CharacterCapabilityRules characterCapabilityRulesDependency,
            CharacterRigConstants characterRigConstantsDependency,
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
            CombatModeRules combatModeRulesDependency,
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
            PlayerEntityStateCopier playerEntityStateCopierDependency,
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
            WallLimbReach wallLimbReachDependency,
            Zenject.DiContainer container
        )
        {
            _container = container;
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
            _characterCapabilityRules = characterCapabilityRulesDependency;
            _characterRigConstants = characterRigConstantsDependency;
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
            _combatModeRules = combatModeRulesDependency;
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
            _playerEntityStateCopier = playerEntityStateCopierDependency;
            _projectileLaunchPoint = projectileLaunchPointDependency;
            _torsoTurn = torsoTurnDependency;
            _visibleActionDefinitionFinder = visibleActionDefinitionFinderDependency;
            _wallFinder = wallFinderDependency;
            _wallGrip = wallGripDependency;
            _network = network;
            _assembler = assembler;
            _weaponAssembler = weaponAssembler;
            _gliderAssembler = gliderAssembler;
            _settings = settings;
            _combatCatalog = combatCatalog;
            _presentationCatalog = presentationCatalog;
            _world = world;
            _game = contexts.game;
            _views = new SpawnedObjectTracker<CharacterView>(network, TryCreate, Destroy);
        }

        public Dictionary<int, CharacterView>.ValueCollection Views => _views.Items;

        public bool TryGetByNetworkId(uint networkId, out CharacterView view)
        {
            foreach (CharacterView candidate in _views.Items)
            {
                if (candidate.NetworkId != networkId)
                    continue;

                view = candidate;

                return true;
            }

            view = null;

            return false;
        }

        public void Initialize()
        {
            _views.Start();
        }

        public void Dispose()
        {
            _views.Stop();
        }

        public void LateTick()
        {
            uint tick = _network.TimeManager.Tick;

            foreach (CharacterView view in _views.Items)
                view.Update(tick);
        }

        internal void Add(int objectId, CharacterView view)
        {
            _views.AddWithoutNetwork(objectId, view);
        }

        private bool TryCreate(NetworkObject networkObject, out CharacterView view)
        {
            view = null;

            if (networkObject.TryGetComponent(out PlayerNetworkBridge bridge) == false)
                return false;

            EntityReplicator replicator = networkObject.GetComponent<EntityReplicator>();
            PlayerPresentationReader reader = new PlayerPresentationReader(new NetworkPlayerEntity(replicator, _game), _combatCatalog,
                characterCapabilityRulesDependency: _characterCapabilityRules,
                combatActionStateMachineDependency: _combatActionStateMachine,
                combatModeRulesDependency: _combatModeRules,
                playerEntityStateCopierDependency: _playerEntityStateCopier
            );

            CreatureRigView rig = networkObject.GetComponentInChildren<CreatureRigView>(true);

            if (rig == null)
                return false;

            _assembler.BindRig(rig);
            view = new CharacterView(
                rig,
                reader,
                bridge,
                _assembler,
                _weaponAssembler,
                _gliderAssembler,
                _combatCatalog,
                _presentationCatalog,
                _settings,
                actionMotionFinderDependency: _actionMotionFinder,
                actionPoseTimingDependency: _actionPoseTiming,
                bodyZoneMeshesDependency: _bodyZoneMeshes,
                bonePlacementDependency: _bonePlacement,
                bowAimDependency: _bowAim,
                bowMotionDependency: _bowMotion,
                characterRigConstantsDependency: _characterRigConstants,
                climbHoldFinderDependency: _climbHoldFinder,
                climbHoldSeparatorDependency: _climbHoldSeparator,
                climbLimbCycleDependency: _climbLimbCycle,
                climbPoseBonesDependency: _climbPoseBones,
                climbPoseProgressDependency: _climbPoseProgress,
                climbTrackPhaseReaderDependency: _climbTrackPhaseReader,
                climbTransitionDependency: _climbTransition,
                combatantHeadTopDependency: _combatantHeadTop,
                combatantTorsoBoneDependency: _combatantTorsoBone,
                footMotionMathDependency: _footMotionMath,
                footReachDependency: _footReach,
                gripReachFactoryDependency: _gripReachFactory,
                handBonePickerDependency: _handBonePicker,
                humanoidLayerOrderFactoryDependency: _humanoidLayerOrderFactory,
                humanoidLayerOrderValidatorDependency: _humanoidLayerOrderValidator,
                lookDirectionDependency: _lookDirection,
                movementStepDependency: _movementStep,
                overhangClearanceDependency: _overhangClearance,
                partTurnDependency: _partTurn,
                projectileLaunchPointDependency: _projectileLaunchPoint,
                torsoTurnDependency: _torsoTurn,
                visibleActionDefinitionFinderDependency: _visibleActionDefinitionFinder,
                wallFinderDependency: _wallFinder,
                wallGripDependency: _wallGrip,
                armReachLimiterDependency: _armReachLimiter,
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

            AttachGizmos(rig, view);

            return true;
        }

        private void AttachGizmos(CreatureRigView rig, CharacterView view)
        {
#if UNITY_EDITOR
            if (rig.TryGetComponent(out CharacterGizmos motion) == false)
            {
                motion = rig.gameObject.AddComponent<CharacterGizmos>();
                _container.Inject(motion);
            }

            motion.Bind(view, _settings, _combatCatalog, _world);

            if (rig.TryGetComponent(out CombatantGizmos shapes) == false)
            {
                shapes = rig.gameObject.AddComponent<CombatantGizmos>();
                _container.Inject(shapes);
            }

            shapes.Bind(view, _game);
#endif
        }

        private void Destroy(CharacterView view)
        {
            Removed?.Invoke(view);
            view.Destroy();
        }
    }
}

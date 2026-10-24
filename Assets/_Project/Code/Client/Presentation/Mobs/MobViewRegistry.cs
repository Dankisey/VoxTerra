using System;
using System.Collections.Generic;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using FishNet.Managing;
using FishNet.Object;
using UnityEngine;
using Zenject;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Client.Presentation.Mobs
{
    public sealed class MobViewRegistry : IInitializable, IDisposable, ILateTickable
    {
        private readonly Zenject.DiContainer _container;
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
        private readonly CreatureActionPoseBlender _creatureActionPoseBlender;
        private readonly CreatureBiteMotion _creatureBiteMotion;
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
        public event Action<MobView> Removed;

        private readonly NetworkManager _network;
        private readonly MobVisualCatalog _catalog;
        private readonly CreatureAssembler _assembler;
        private readonly IWorld _world;
        private readonly GameContext _game;
        private readonly MobAttackPoser _attackPoser;
        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;
        private readonly SpawnedObjectTracker<MobView> _views;

        public MobViewRegistry(
            NetworkManager network,
            MobVisualCatalog catalog,
            CreatureAssembler assembler,
            IWorld world,
            Contexts contexts,
            CombatCatalog combat,
            ActionPresentationCatalog presentation,
            ISimulationClock clock,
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
            CreatureActionPoseBlender creatureActionPoseBlenderDependency,
            CreatureBiteMotion creatureBiteMotionDependency,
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
            WallLimbReach wallLimbReachDependency,
            Zenject.DiContainer container
        )
        {
            _container = container;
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
            _creatureActionPoseBlender = creatureActionPoseBlenderDependency;
            _creatureBiteMotion = creatureBiteMotionDependency;
            _creaturePoser = creaturePoserDependency;
            _creatureSpeciesValidator = creatureSpeciesValidatorDependency;
            _damageFlashPainter = damageFlashPainterDependency;
            _footMotionMath = footMotionMathDependency;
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
            _network = network;
            _catalog = catalog;
            _assembler = assembler;
            _world = world;
            _game = contexts.game;
            _attackPoser = new MobAttackPoser(combat, presentation, clock, catalog.AttackPose,
                actionPoseTimingDependency: _actionPoseTiming,
                creatureActionPoseBlenderDependency: _creatureActionPoseBlender,
                creatureBiteMotionDependency: _creatureBiteMotion
            );
            _combat = combat;
            _presentation = presentation;
            _views = new SpawnedObjectTracker<MobView>(network, TryCreate, Destroy);
        }

        public Dictionary<int, MobView>.ValueCollection Views => _views.Items;

        public bool TryGetByNetworkId(uint networkId, out MobView view)
        {
            foreach (MobView candidate in _views.Items)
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
            float deltaTime = Time.deltaTime;
            uint tick = _network.TimeManager.Tick;
            float alpha = (float)_network.TimeManager.GetTickPercentAsDouble();

            foreach (MobView view in _views.Items)
            {
                if (TryGetHolderOf(view, out MobView holder))
                    holder.ReachFor(view);
            }

            foreach (MobView view in _views.Items)
                view.Update(deltaTime, tick, alpha);

            // Attach only after every holder hand has its current-frame pose.
            foreach (MobView view in _views.Items)
            {
                TryGetHolderOf(view, out MobView holder);
                view.HangOnHolderHand(holder, tick, deltaTime);
                view.UpdateStatusPresentation(tick, deltaTime);
            }
        }

        private bool TryGetHolderOf(MobView view, out MobView holder)
        {
            holder = null;

            return view.TryGetHolderNetworkId(out uint holderNetworkId) && TryGetByNetworkId(holderNetworkId, out holder);
        }

        private bool TryCreate(NetworkObject networkObject, out MobView view)
        {
            view = null;
            bool isCreature = networkObject.TryGetComponent(out MobNetworkBridge _);

            if (isCreature == false || networkObject.TryGetComponent(out EntityReplicator replicator) == false)
                return false;

            view = new MobView(replicator, _game, _catalog, _assembler, _attackPoser, _combat, _presentation, _world,
                actionMotionFinderDependency: _actionMotionFinder,
                actionPoseTimingDependency: _actionPoseTiming,
                bodyZoneMeshesDependency: _bodyZoneMeshes,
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
                combatantHeadTopDependency: _combatantHeadTop,
                combatantTorsoBoneDependency: _combatantTorsoBone,
                creaturePoserDependency: _creaturePoser,
                creatureSpeciesValidatorDependency: _creatureSpeciesValidator,
                damageFlashPainterDependency: _damageFlashPainter,
                footMotionMathDependency: _footMotionMath,
                footReachDependency: _footReach,
                gripReachFactoryDependency: _gripReachFactory,
                handBonePickerDependency: _handBonePicker,
                heldBodyReachDependency: _heldBodyReach,
                humanoidLayerOrderFactoryDependency: _humanoidLayerOrderFactory,
                humanoidLayerOrderValidatorDependency: _humanoidLayerOrderValidator,
                lookDirectionDependency: _lookDirection,
                mobActionInputReaderDependency: _mobActionInputReader,
                movementStepDependency: _movementStep,
                overhangClearanceDependency: _overhangClearance,
                partTurnDependency: _partTurn,
                projectileLaunchPointDependency: _projectileLaunchPoint,
                staggerPresentationRulesDependency: _staggerPresentationRules,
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
                seededFractionDependency: _seededFraction,
                stepLayoutCalculatorDependency: _stepLayoutCalculator,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                wallLimbReachDependency: _wallLimbReach
            );

#if UNITY_EDITOR
            if (networkObject.TryGetComponent(out CombatantGizmos shapes) == false)
            {
                shapes = networkObject.gameObject.AddComponent<CombatantGizmos>();
                _container.Inject(shapes);
            }

            shapes.Bind(view, _game);
#endif

            return true;
        }

        private void Destroy(MobView view)
        {
            Removed?.Invoke(view);
            view.Destroy();
        }
    }
}

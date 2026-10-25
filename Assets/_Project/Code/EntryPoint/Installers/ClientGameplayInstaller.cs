#if !UNITY_SERVER
using _Project.Code.Client.Features.Input;
using _Project.Code.Client.Net;
using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Camera;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Characters.Stage;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Death;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using _Project.Code.Client.Presentation.WorldDebug;
#endif
using _Project.Code.Client.UI.CombatDebug;
using _Project.Code.Client.UI.Crosshair;
using _Project.Code.Client.UI.GameplayMenus;
using _Project.Code.Client.UI.GameplayMenus.CharacterEditor;
using _Project.Code.Client.UI.GameplayMenus.EscapeMenu;
using _Project.Code.Client.UI.GameplayMenus.InviteFriends;
using _Project.Code.Client.UI.GameplayMenus.PalettePicker;
using _Project.Code.Client.UI.GameplayMenus.SessionLoading;
using _Project.Code.Client.UI.Screens;
using _Project.Code.Client.UI.DebugOverlay;
using _Project.Code.Client.UI.Vitals;
using _Project.Code.Client.World;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.World.Meshing;
using _Project.Code.Shared.World.Streaming;
using Zenject;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.EntryPoint.Installers
{
    public sealed class ClientGameplayInstaller : Installer<GameplayAssets, ClientGameplayInstaller>
    {
        private const int CAMERA_BINDER_ORDER = 0;
        private const int CHARACTER_RIG_ORDER = 40;
        private const int CHARACTER_VIEWS_ORDER = 50;
        private const int CHARACTER_STAGE_ORDER = 55;
        private const int CREATURES_ORDER = 60;
        private const int MOBS_ORDER = 65;
        private const int COMBATANT_STATE_ORDER = 67;
        private const int DEATH_SHATTER_ORDER = 68;
        private const int RESTING_PROJECTILES_ORDER = 69;
        private const int ACTION_VISUALS_ORDER = 70;
        private const int STRIKE_MARKERS_ORDER = 71;
        private const int CAMERA_ORDER = 100;
        private const int STAGGER_STARS_ORDER = 110;
        private const int CHUNK_BOUNDARIES_ORDER = 120;
        private const int BODY_SHAPES_ORDER = 121;
        private const int WORLD_OVERLAY_ORDER = 1000;
        private const int COMBAT_OVERLAY_ORDER = 1001;

        private readonly GameplayAssets _assets;
        private readonly BonePlacement _bonePlacement;
        private readonly BowStringVisualFactory _bowStringVisualFactory;
        private readonly CreatureLayerOrderFactory _creatureLayerOrderFactory;
        private readonly CreatureLegLayout _creatureLegLayout;
        private readonly CreatureWingFinder _creatureWingFinder;
        private readonly DamageFlashPainter _damageFlashPainter;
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
        private readonly GenericPoseLayerOrder _genericPoseLayerOrder;
        private readonly GroundWingSupportPose _groundWingSupportPose;
        private readonly HumanRestSizeReader _humanRestSizeReader;
        private readonly MovementStep _movementStep;
        private readonly PairGroundProbe _pairGroundProbe;
        private readonly StepLayoutCalculator _stepLayoutCalculator;
        private readonly WallPawPlacement _wallPawPlacement;
        private readonly BoneBlender _boneBlender;
        private readonly DodgePose _dodgePose;

        public ClientGameplayInstaller(GameplayAssets assets,
            BonePlacement bonePlacementDependency,
            BowStringVisualFactory bowStringVisualFactoryDependency,
            CreatureLayerOrderFactory creatureLayerOrderFactoryDependency,
            CreatureLegLayout creatureLegLayoutDependency,
            CreatureWingFinder creatureWingFinderDependency,
            DamageFlashPainter damageFlashPainterDependency,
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
            GenericPoseLayerOrder genericPoseLayerOrderDependency,
            GroundWingSupportPose groundWingSupportPoseDependency,
            HumanRestSizeReader humanRestSizeReaderDependency,
            MovementStep movementStepDependency,
            PairGroundProbe pairGroundProbeDependency,
            StepLayoutCalculator stepLayoutCalculatorDependency,
            WallPawPlacement wallPawPlacementDependency,
            BoneBlender boneBlenderDependency,
            DodgePose dodgePoseDependency
        )
        {
            _dodgePose = dodgePoseDependency;
            _boneBlender = boneBlenderDependency;
            _bonePlacement = bonePlacementDependency;
            _bowStringVisualFactory = bowStringVisualFactoryDependency;
            _creatureLayerOrderFactory = creatureLayerOrderFactoryDependency;
            _creatureLegLayout = creatureLegLayoutDependency;
            _creatureWingFinder = creatureWingFinderDependency;
            _damageFlashPainter = damageFlashPainterDependency;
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
            _genericPoseLayerOrder = genericPoseLayerOrderDependency;
            _groundWingSupportPose = groundWingSupportPoseDependency;
            _humanRestSizeReader = humanRestSizeReaderDependency;
            _movementStep = movementStepDependency;
            _pairGroundProbe = pairGroundProbeDependency;
            _stepLayoutCalculator = stepLayoutCalculatorDependency;
            _wallPawPlacement = wallPawPlacementDependency;
            _assets = assets;
        }

        public override void InstallBindings()
        {
            BindWorld();
            BindMenus();
            BindInput();
            BindCamera();
            BindClientHandshake();
            BindInputDebugKeys();
            BindCharacters();
            BindCombatPresentation();
            BindCreatures();
            BindMobs();
            BindCombatants();
            BindDebugUI();
        }

        private void BindWorld()
        {
            Container.BindInterfacesAndSelfTo<ChunkViewPool>().AsSingle();
            Container.Bind<IChunkResidencySource>().To<CameraResidencySource>().AsSingle();
        }

        private void BindMenus()
        {
            Container.BindInterfacesAndSelfTo<GameplayMenusDocument>()
                .AsSingle()
                .WithArguments(_assets.PanelSettings, _assets.GameplayMenusLayout);
            Container.BindInterfacesAndSelfTo<MenuScreenStack>().AsSingle();
            Container.BindInterfacesAndSelfTo<ConfirmDialog>().AsSingle();
            Container.Bind<ElementBinder>().AsTransient();
            Container.Bind<InviteFriendsViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<InviteFriendsView>().AsSingle();
            Container.Bind<EscapeMenuViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<EscapeMenuView>().AsSingle();
            Container.Bind<SessionLoadingViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<SessionLoadingView>().AsSingle();
            Container.Bind<AppearanceChoices>().AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterEditorViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterEditorView>().AsSingle();
            Container.Bind<PalettePickerViewModel>().AsSingle();
            Container.BindInterfacesAndSelfTo<PalettePickerView>().AsSingle();
        }

        private void BindInput()
        {
            Container.Bind<CameraSettings>().FromInstance(_assets.CameraSettings).AsSingle();
            Container.Bind<CombatCameraInputState>().AsSingle();
            Container.BindInterfacesAndSelfTo<MouseLook>().AsSingle();
            Container.BindInterfacesAndSelfTo<DesktopInputSource>().AsSingle();
            Container.BindInterfacesAndSelfTo<CursorLock>().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalInputSender>().AsSingle();
        }

        private void BindCamera()
        {
            Container.BindInterfacesAndSelfTo<FollowCamera>().FromComponentInHierarchy().AsSingle();
            Container.BindInterfacesAndSelfTo<LocalPlayerCameraBinder>().AsSingle();
            Container.BindExecutionOrder<LocalPlayerCameraBinder>(CAMERA_BINDER_ORDER);
            Container.BindExecutionOrder<FollowCamera>(CAMERA_ORDER);
        }

        private void BindClientHandshake()
        {
            Container.BindInterfacesAndSelfTo<WorldSeedReceiver>().AsSingle();
            Container.Bind<CombatContentState>().AsSingle();
            Container.BindInterfacesAndSelfTo<JoinRequester>().AsSingle();
            Container.BindInterfacesAndSelfTo<AppearanceRequester>().AsSingle();
            Container.BindInterfacesAndSelfTo<ClientEntityMirror>().AsSingle();
        }

        private void BindInputDebugKeys()
        {
            Container.BindInterfacesAndSelfTo<CombatDebugKeys>().AsSingle();
            Container.BindInterfacesAndSelfTo<MobDebugKeys>().AsSingle();
        }

        private void BindCharacters()
        {
            Container.Bind<CharacterAssembler>()
                .FromMethod(_ => new CharacterAssembler(_assets.CharacterCatalog, _assets.CharacterMaterial,
                    rig: _assets.CharacterRig,
                    bonePlacementDependency: _bonePlacement,
                    damageFlashPainterDependency: _damageFlashPainter,
                    humanRestSizeReaderDependency: _humanRestSizeReader,
                    partPicker: Container.Resolve<AppearancePartPicker>(),
                    colorGroupPainter: Container.Resolve<ColorGroupPainter>()
                ))
                .AsSingle();
            Container.Bind<WeaponAssembler>()
                .FromMethod(_ => new WeaponAssembler(_assets.WeaponVisualCatalog, _assets.CharacterMaterial,
                    bonePlacementDependency: _bonePlacement,
                    bowStringVisualFactoryDependency: _bowStringVisualFactory
                ))
                .AsSingle();
            Container.Bind<GliderWingAssembler>()
                .AsSingle()
                .WithArguments(_assets.CharacterAnimation);
            Container.BindInterfacesAndSelfTo<UpdraftStreakEmitter>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.Bind<CharacterAnimationSettings>().FromInstance(_assets.CharacterAnimation).AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterViewRegistry>().AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterRigDriver>().AsSingle();
            Container.BindExecutionOrder<CharacterRigDriver>(CHARACTER_RIG_ORDER);
            Container.BindExecutionOrder<CharacterViewRegistry>(CHARACTER_VIEWS_ORDER);
            Container.Bind<StagePodiumBuilder>().AsSingle();
            Container.BindInterfacesAndSelfTo<CharacterStage>()
                .AsSingle()
                .WithArguments(_assets.CharacterStage, _assets.CharacterMaterial);
            Container.BindExecutionOrder<CharacterStage>(CHARACTER_STAGE_ORDER);
        }

        private void BindCombatPresentation()
        {
            Container.Bind<ActionPresentationCatalog>().FromInstance(_assets.ActionPresentationCatalog).AsSingle();
            Container.Bind<CombatVisualCatalog>().FromInstance(_assets.CombatVisualCatalog).AsSingle();
            Container.BindInterfacesAndSelfTo<ProjectilePresentationService>()
                .AsSingle()
                .WithArguments(_assets.CombatVisualCatalog, _assets.CharacterMaterial);
            Container.BindExecutionOrder<ProjectilePresentationService>(RESTING_PROJECTILES_ORDER);
            Container.BindInterfacesAndSelfTo<ZonePresentationService>()
                .AsSingle()
                .WithArguments(_assets.CombatVisualCatalog, _assets.AreaMaterial, _assets.CharacterMaterial);
            Container.BindInterfacesAndSelfTo<CombatFeedbackPresentationService>().AsSingle();
            Container.BindInterfacesAndSelfTo<ParrySparkPresentationService>()
                .AsSingle()
                .WithArguments(_assets.CombatVisualCatalog, _assets.ActionPresentationCatalog, _assets.AreaMaterial);
            Container.BindInterfacesAndSelfTo<ActionVisualPresentationService>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial, _assets.CharacterMaterial);
            Container.BindExecutionOrder<ActionVisualPresentationService>(ACTION_VISUALS_ORDER);
            Container.BindInterfacesAndSelfTo<StrikeMarkerPresentationService>()
                .AsSingle()
                .WithArguments(_assets.ActionPresentationCatalog, _assets.CombatVisualCatalog, _assets.AreaMaterial);
            Container.BindExecutionOrder<StrikeMarkerPresentationService>(STRIKE_MARKERS_ORDER);
        }

        private void BindCreatures()
        {
            Container.Bind<CreatureAssembler>()
                .FromMethod(_ => new CreatureAssembler(_assets.CharacterMaterial, Container.Resolve<GameObjectFactory>(),
                    bonePlacementDependency: _bonePlacement,
                    creatureLayerOrderFactoryDependency: _creatureLayerOrderFactory,
                    creatureLegLayoutDependency: _creatureLegLayout,
                    creatureWingFinderDependency: _creatureWingFinder,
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
                    genericPoseLayerOrderDependency: _genericPoseLayerOrder,
                    groundWingSupportPoseDependency: _groundWingSupportPose,
                    humanRestSizeReaderDependency: _humanRestSizeReader,
                    movementStepDependency: _movementStep,
                    pairGroundProbeDependency: _pairGroundProbe,
                    stepLayoutCalculatorDependency: _stepLayoutCalculator,
                    wallPawPlacementDependency: _wallPawPlacement,
                    boneBlenderDependency: _boneBlender,
                    dodgePoseDependency: _dodgePose,
                    container: Container
                ))
                .AsSingle();
        }

        private void BindMobs()
        {
            Container.Bind<MobVisualCatalog>().FromInstance(_assets.MobVisualCatalog).AsSingle();
            Container.BindInterfacesAndSelfTo<MobViewRegistry>().AsSingle();
            Container.BindExecutionOrder<MobViewRegistry>(MOBS_ORDER);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Container.BindInterfacesAndSelfTo<MobDebugDisplay>().AsSingle().WithArguments(_assets.AreaMaterial);
#endif
        }

        private void BindCombatants()
        {
            Container.Bind<CombatantViews>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatantBodyStatePresentationService>()
                .AsSingle()
                .WithArguments(_assets.OutlineMaterial);
            Container.BindExecutionOrder<CombatantBodyStatePresentationService>(COMBATANT_STATE_ORDER);
            Container.BindInterfacesAndSelfTo<CombatantHealthBarPresentationService>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<CombatantHealthBarPresentationService>(COMBATANT_STATE_ORDER);
            Container.BindInterfacesAndSelfTo<StaggerStarsPresentationService>()
                .AsSingle()
                .WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<StaggerStarsPresentationService>(STAGGER_STARS_ORDER);
            Container.BindInterfacesAndSelfTo<DeathShatterPresentationService>()
                .AsSingle()
                .WithArguments(_assets.CharacterMaterial);
            Container.BindExecutionOrder<DeathShatterPresentationService>(DEATH_SHATTER_ORDER);
        }

        private void BindDebugUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Container.BindInterfacesAndSelfTo<ChunkBoundaryDisplay>().AsSingle().WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<ChunkBoundaryDisplay>(CHUNK_BOUNDARIES_ORDER);
            Container.BindInterfacesAndSelfTo<CombatantShapeDisplay>().AsSingle().WithArguments(_assets.AreaMaterial);
            Container.BindExecutionOrder<CombatantShapeDisplay>(BODY_SHAPES_ORDER);
#endif
            Container.BindInterfacesAndSelfTo<WorldDebugOverlay>().AsSingle();
            Container.BindExecutionOrder<WorldDebugOverlay>(WORLD_OVERLAY_ORDER);
            Container.BindInterfacesAndSelfTo<Crosshair>().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayerVitalsHud>().AsSingle();
            Container.BindInterfacesAndSelfTo<CombatDebugOverlay>().AsSingle();
            Container.BindExecutionOrder<CombatDebugOverlay>(COMBAT_OVERLAY_ORDER);
        }
    }
}
#endif

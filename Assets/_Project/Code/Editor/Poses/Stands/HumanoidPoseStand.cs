using System;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.InputRules;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.Ability.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Gameplay.PlayerSimulation;

namespace _Project.Code.Editor.Poses.Stands
{
    public sealed class HumanoidPoseStand : IDisposable
    {
        private readonly AuthoringComposition _composition = new AuthoringComposition();
        public const int FRAMES_PER_TICK = 2;
        public const float FRAME_SECONDS = 1f / 60f;

        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const string PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const uint START_TICK = 1000u;

        private const float START_TIME = 10f;

        private readonly Scene _scene;
        private readonly CreatureRigView _rig;
        private readonly HumanoidPose _pose;
        private readonly HumanoidPoseDriver _driver;
        private readonly IWorld _world;
        private readonly CharacterAnimationSettings _animation;

        private CharacterAssembly _body;
        private HumanoidPoseInput _input;
        private uint _tick = START_TICK;
        private int _frame;
        private float _now = START_TIME;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly CombatHitShapeValidator _combatHitShapeValidator = new CombatHitShapeValidator();
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator = new CombatTargetLimitValidator();
        private readonly LivingEntityFinder _livingEntityFinder = new LivingEntityFinder();
        private readonly ProjectileLaunchPoint _projectileLaunchPoint = new ProjectileLaunchPoint(characterRigConstantsDependency: new CharacterRigConstants(), voxelRaycastDependency: new VoxelRaycast());
        public HumanoidPoseStand(IWorld world)
        {
            _characterProportionCalculator = _composition.Get<CharacterProportionCalculator>();
            _scene = EditorSceneManager.NewPreviewScene();

            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            _animation = animation;
            _world = world;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            Presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);
            WeaponVisualCatalog weapons = AssetDatabase.LoadAssetAtPath<WeaponVisualCatalog>(WEAPONS_PATH);

            Root = new GameObject("Humanoid pose stand");
            SceneManager.MoveGameObjectToScene(Root, _scene);
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH), Root.transform, false);
            _rig = new AuthoringComposition().AddComponent<CreatureRigView>(Root);
            _rig.Bind(AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH));

            _pose = new HumanoidPose(
                _rig,
                new WeaponAssembler(weapons, material,
                    bonePlacementDependency: _composition.Get<BonePlacement>(),
                    bowStringVisualFactoryDependency: _composition.Get<BowStringVisualFactory>()
                ),
                new GliderWingAssembler(animation),
                Combat,
                Presentation,
                animation,
                actionMotionFinderDependency: new ActionMotionFinder(
                    actionPoseTimingDependency: new ActionPoseTiming(
                        actionInputRulesDependency: new ActionInputRules(
                            actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
                        )
                    ),
                    visibleActionDefinitionFinderDependency: new VisibleActionDefinitionFinder(playerPlayingActionDependency: new PlayerPlayingAction())
                ),
                actionPoseTimingDependency: new ActionPoseTiming(
                    actionInputRulesDependency: new ActionInputRules(
                        actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
                    )
                ),
                armReachLimiterDependency: new ArmReachLimiter(),
                bonePlacementDependency: new BonePlacement(),
                bowAimDependency: new BowAim(
                    actionChargeDependency: new ActionCharge(),
                    bowMotionDependency: new BowMotion(characterBodyVolumeDependency: new CharacterBodyVolume()),
                    chargedShotsDependency: new ChargedShots(
                        actionChargeDependency: new ActionCharge(),
                        actionInputRulesDependency: new ActionInputRules(
                            actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
                        )
                    ),
                    projectileAimDependency: new ProjectileAim(
                        claimedAimPointDependency: new ClaimedAimPoint(combatAimRayCastDependency: new CombatAimRayCast(voxelRaycastDependency: new VoxelRaycast())),
                        combatAimOriginDependency: new CombatAimOrigin(),
                        lookDirectionDependency: new LookDirection()
                    ),
                    projectileLaunchCreatorDependency: new ProjectileLaunchCreator(
                        chargedShotsDependency: new ChargedShots(
                            actionChargeDependency: new ActionCharge(),
                            actionInputRulesDependency: new ActionInputRules(
                                actionInputRuleModulesDependency: new ActionInputRuleModules(combatActionPhaseReaderDependency: new CombatActionPhaseReader())
                            )
                        ),
                        lookDirectionDependency: new LookDirection(),
                        projectileAimDependency: new ProjectileAim(
                            claimedAimPointDependency: new ClaimedAimPoint(combatAimRayCastDependency: new CombatAimRayCast(voxelRaycastDependency: new VoxelRaycast())),
                            combatAimOriginDependency: new CombatAimOrigin(),
                            lookDirectionDependency: new LookDirection()
                        ),
                        projectileLaunchPointDependency: new ProjectileLaunchPoint(characterRigConstantsDependency: new CharacterRigConstants(), voxelRaycastDependency: new VoxelRaycast()),
                        abilityAimCalculatorDependency: new AbilityAimCalculator(
                            claimedAimPoint: new ClaimedAimPoint(combatAimRayCastDependency: new CombatAimRayCast(voxelRaycastDependency: new VoxelRaycast())),
                            modules: new CombatTargetingModules(
                                combatHitShapeValidatorDependency: _combatHitShapeValidator,
                                combatTargetLimitValidatorDependency: _combatTargetLimitValidator,
                                livingEntityFinderDependency: _livingEntityFinder,
                                projectileLaunchPointDependency: _projectileLaunchPoint
                            ),
                            lookDirection: new LookDirection(),
                            aimOrigin: new CombatAimOrigin()
                        )
                    ),
                    projectileLaunchPointDependency: new ProjectileLaunchPoint(characterRigConstantsDependency: new CharacterRigConstants(), voxelRaycastDependency: new VoxelRaycast())
                ),
                bowMotionDependency: new BowMotion(characterBodyVolumeDependency: new CharacterBodyVolume()),
                climbHoldBlenderDependency: new ClimbHoldBlender(),
                climbHoldFinderDependency: new ClimbHoldFinder(voxelRaycastDependency: new VoxelRaycast()),
                climbHoldSeparatorDependency: new ClimbHoldSeparator(),
                climbLimbCycleDependency: new ClimbLimbCycle(),
                climbPoseBonesDependency: new ClimbPoseBones(),
                climbPoseProgressDependency: new ClimbPoseProgress(),
                climbTrackPhaseReaderDependency: new ClimbTrackPhaseReader(),
                climbTransitionDependency: new ClimbTransition(wallFinderDependency: new WallFinder()),
                dodgePoseDependency: new DodgePose(footMotionMathDependency: new FootMotionMath()),
                footCadenceDependency: new FootCadence(footReachDependency: new FootReach()),
                footGroundQueryDependency: new FootGroundQuery(),
                footLegIndicesDependency: new FootLegIndices(),
                footMotionDependency: new FootMotion(
                    footGroundQueryDependency: new FootGroundQuery(),
                    footMotionMathDependency: new FootMotionMath(),
                    footReachDependency: new FootReach()
                ),
                footMotionMathDependency: new FootMotionMath(),
                footPairTargetsDependency: new FootPairTargets(),
                footReachDependency: new FootReach(),
                footReachLimitDependency: new FootReachLimit(),
                footStepperDependency: new FootStepper(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach()),
                footTurnRulesDependency: new FootTurnRules(),
                gripReachFactoryDependency: new GripReachFactory(),
                handBonePickerDependency: new HandBonePicker(),
                humanoidLayerOrderFactoryDependency: new HumanoidLayerOrderFactory(),
                humanoidLayerOrderValidatorDependency: new HumanoidLayerOrderValidator(
                    genericPoseLayerOrderDependency: new GenericPoseLayerOrder(),
                    humanoidLayerOrderFactoryDependency: new HumanoidLayerOrderFactory()
                ),
                lookDirectionDependency: new LookDirection(),
                movementStepDependency: new MovementStep(),
                overhangClearanceDependency: new OverhangClearance(voxelRaycastDependency: new VoxelRaycast()),
                pairGroundProbeDependency: new PairGroundProbe(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach()),
                partTurnDependency: new PartTurn(),
                poseTrackSamplerDependency: new PoseTrackSampler(
                    motionCurveDependency: new MotionCurve(),
                    posePartGeometryBlenderDependency: new PosePartGeometryBlender(),
                    posePartGeometryFactoryDependency: new PosePartGeometryFactory()
                ),
                stepLayoutCalculatorDependency: new StepLayoutCalculator(
                    footCadenceDependency: new FootCadence(footReachDependency: new FootReach()),
                    footStepperDependency: new FootStepper(footGroundQueryDependency: new FootGroundQuery(), footReachDependency: new FootReach())
                ),
                torsoTurnDependency: new TorsoTurn(),
                wallFinderDependency: new WallFinder(),
                wallGripDependency: new WallGrip(),
                posePartGeometryFactoryDependency: new PosePartGeometryFactory(),
                wallLimbReachDependency: new WallLimbReach(footReachDependency: new FootReach())
            );
            _driver = new HumanoidPoseDriver(world, animation,
                boneBlenderDependency: new BoneBlender(bonePlacementDependency: new BonePlacement()),
                characterProportionCalculatorDependency: new CharacterProportionCalculator(humanRestSizeReaderDependency: new HumanRestSizeReader()),
                movementStepDependency: new MovementStep()
            );
            _input.NeedsOwnSmoothing = true;
            _input.RootRotation = Quaternion.identity;
        }

        public delegate void InputChange(uint tick, ref HumanoidPoseInput input);

        public CombatCatalog Combat { get; }

        public ActionPresentationCatalog Presentation { get; }

        public GameObject Root { get; }

        public HumanoidPose Pose => _pose;

        public PoseFrame PreviewFrame => new PoseFrame(
            _input,
            _rig,
            _characterProportionCalculator.Of(_rig, _rig.transform.lossyScale.y, _animation),
            0f,
            0f,
            0f,
            _world,
            _animation,
            dodgePoseShare: _pose.Body.DodgePoseShare,
            movementStepDependency: _composition.Get<MovementStep>()
        );

        public Transform RigTransform => _rig.transform;

        public uint Tick => _tick;

        public float Now => _now;

        public AppearanceSet DefaultAppearance => AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(PARTS_PATH).DefaultAppearance;

        public void AssembleBody(AppearanceSet appearance)
        {
            CharacterPartCatalog parts = AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(PARTS_PATH);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            _body = new CharacterAssembler(parts, material,
                bonePlacementDependency: _composition.Get<BonePlacement>(),
                damageFlashPainterDependency: _composition.Get<DamageFlashPainter>(),
                humanRestSizeReaderDependency: _composition.Get<HumanRestSizeReader>(),
                partPicker: _composition.Get<AppearancePartPicker>(),
                colorGroupPainter: _composition.Get<ColorGroupPainter>()
            ).Assemble(_rig, appearance, _pose.Equipment.RenderParts);
        }

        public void RunTicks(int ticks, InputChange change, IPoseFrameWatcher watcher)
        {
            for (int index = 0; index < ticks * FRAMES_PER_TICK; index++)
                RunFrame(change, watcher);
        }

        public void RunFrame(InputChange change, IPoseFrameWatcher watcher)
        {
            int frameInTick = _frame % FRAMES_PER_TICK;

            if (frameInTick == 0)
            {
                _tick++;
                change(_tick, ref _input);
            }

            float alpha = frameInTick / (float)FRAMES_PER_TICK;
            _input.Clock = new PoseClock(_tick, alpha, FRAME_SECONDS, _now);
            _driver.Drive(_pose, _input);
            _body?.FitTorso();

            watcher?.CaptureIfDue(_frame, Root.transform);

            _frame++;
            _now += FRAME_SECONDS;
        }

        public void Dispose()
        {
            EditorSceneManager.ClosePreviewScene(_scene);
        }
    }
}

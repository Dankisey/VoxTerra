using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CharacterPresentationLifetimeTests
    {
        private const string PLAYER_PATH = "Assets/_Project/Prefabs/Player.prefab";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string WEAPONS_PATH = "Assets/_Project/Settings/Combat/WeaponModels/WeaponVisualCatalog.asset";
        private const float SETTLE_SECONDS = 1f;

        private Scene _scene;
        private GameObject _root;
        private CreatureRigView _rig;
        private CharacterView _view;
        private CharacterAppearanceBinding _appearance;
        private GameEntity _entity;
        private CharacterAnimationSettings _animation;
        private AppearanceSet _set;
        private Material _material;
        private readonly MobActionInputReader _mobActionInputReader;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public CharacterPresentationLifetimeTests()
        {
            _mobActionInputReader = _testComposition.Get<MobActionInputReader>();
        }

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            GameObject prefab = Load<GameObject>(PLAYER_PATH);
            _root = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene);
            _testComposition.Container.InjectGameObject(_root);
            _rig = _root.GetComponentInChildren<CreatureRigView>();
            _rig.Bind(Load<CreatureRigDefinition>(RIG_PATH));
            CharacterPartCatalog parts = Load<CharacterPartCatalog>(PARTS_PATH);
            _set = new AppearanceSet(parts.DefaultPreset);
            _material = Load<Material>(MATERIAL_PATH);
            _animation = Load<CharacterAnimationSettings>(ANIMATION_PATH);
            CharacterAssembler assembler = new CharacterAssembler(parts, _material, bonePlacementDependency: _testComposition.Get<BonePlacement>(), damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>());
            _entity = new Contexts().game.CreateEntity();
            _view = new CharacterView(
                _rig,
                new PlayerPresentationReader(new FixedPlayerEntity(_entity), null, characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(), combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(), combatModeRulesDependency: _testComposition.Get<CombatModeRules>(), playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>()),
                _root.GetComponent<PlayerNetworkBridge>(),
                assembler,
                new WeaponAssembler(Load<WeaponVisualCatalog>(WEAPONS_PATH), _material, bonePlacementDependency: _testComposition.Get<BonePlacement>(), bowStringVisualFactoryDependency: _testComposition.Get<BowStringVisualFactory>()),
                new GliderWingAssembler(_animation),
                Load<CombatCatalog>(COMBAT_PATH),
                Load<ActionPresentationCatalog>(PRESENTATION_PATH),
                _animation, actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(), actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>(), bodyZoneMeshesDependency: _testComposition.Get<BodyZoneMeshes>(), bonePlacementDependency: _testComposition.Get<BonePlacement>(), bowAimDependency: _testComposition.Get<BowAim>(), bowMotionDependency: _testComposition.Get<BowMotion>(), characterRigConstantsDependency: _testComposition.Get<CharacterRigConstants>(), climbHoldFinderDependency: _testComposition.Get<ClimbHoldFinder>(), climbHoldSeparatorDependency: _testComposition.Get<ClimbHoldSeparator>(), climbLimbCycleDependency: _testComposition.Get<ClimbLimbCycle>(), climbPoseBonesDependency: _testComposition.Get<ClimbPoseBones>(), climbPoseProgressDependency: _testComposition.Get<ClimbPoseProgress>(), climbTrackPhaseReaderDependency: _testComposition.Get<ClimbTrackPhaseReader>(), climbTransitionDependency: _testComposition.Get<ClimbTransition>(), combatantHeadTopDependency: _testComposition.Get<CombatantHeadTop>(), combatantTorsoBoneDependency: _testComposition.Get<CombatantTorsoBone>(), footMotionMathDependency: _testComposition.Get<FootMotionMath>(), footReachDependency: _testComposition.Get<FootReach>(), gripReachFactoryDependency: _testComposition.Get<GripReachFactory>(), handBonePickerDependency: _testComposition.Get<HandBonePicker>(), humanoidLayerOrderFactoryDependency: _testComposition.Get<HumanoidLayerOrderFactory>(), humanoidLayerOrderValidatorDependency: _testComposition.Get<HumanoidLayerOrderValidator>(), lookDirectionDependency: _testComposition.Get<LookDirection>(), movementStepDependency: _testComposition.Get<MovementStep>(), overhangClearanceDependency: _testComposition.Get<OverhangClearance>(), partTurnDependency: _testComposition.Get<PartTurn>(), projectileLaunchPointDependency: _testComposition.Get<ProjectileLaunchPoint>(), torsoTurnDependency: _testComposition.Get<TorsoTurn>(), visibleActionDefinitionFinderDependency: _testComposition.Get<VisibleActionDefinitionFinder>(), wallFinderDependency: _testComposition.Get<WallFinder>(), wallGripDependency: _testComposition.Get<WallGrip>(), armReachLimiterDependency: _testComposition.Get<ArmReachLimiter>(), climbHoldBlenderDependency: _testComposition.Get<ClimbHoldBlender>(), dodgePoseDependency: _testComposition.Get<DodgePose>(), footCadenceDependency: _testComposition.Get<FootCadence>(), footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(), footLegIndicesDependency: _testComposition.Get<FootLegIndices>(), footMotionDependency: _testComposition.Get<FootMotion>(), footPairTargetsDependency: _testComposition.Get<FootPairTargets>(), footReachLimitDependency: _testComposition.Get<FootReachLimit>(), footStepperDependency: _testComposition.Get<FootStepper>(), footTurnRulesDependency: _testComposition.Get<FootTurnRules>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(), stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(), posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(), wallLimbReachDependency: _testComposition.Get<WallLimbReach>());
            _appearance = new CharacterAppearanceBinding(_rig, assembler, renderParts: _view.RenderParts, characterRigConstantsDependency: _testComposition.Get<CharacterRigConstants>());
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);

            _view.Destroy();
            _appearance.Destroy();
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void View_BuildsNoBodyPartsUntilShapeAndAppearanceArrive()
        {
            _view.Update(0u);

            Assert.That(_view.IsReady, Is.False);
            Assert.That(_view.RenderParts.BodyRenderers.Count, Is.Zero, "Nothing is shown before any data");

            _entity.AddCapsuleShape(CharacterRigConstants.SHAPE_HEIGHT / 4f, CharacterRigConstants.SHAPE_HEIGHT);
            _view.Update(0u);

            Assert.That(_view.RenderParts.BodyRenderers.Count, Is.Zero, "Shape alone does not show an empty body");

            _entity.AddAppearance(_set);
            _view.Update(0u);

            Assert.That(_view.IsReady, Is.True);
            Assert.That(_view.RenderParts.BodyRenderers.Count, Is.GreaterThanOrEqualTo(CharacterCatalogLimits.MAIN_SLOT_COUNT));
        }

        [Test]
        public void EmptyAppearance_WaitsForThePartsWithoutChangingTheScaleRule()
        {
            MovementBody body = Body();
            _appearance.Refresh(body, default(AppearanceSet));

            Assert.That(_appearance.HasAssembly, Is.False);
            Assert.That(_appearance.Renderers, Is.Null);
            Assert.That(_rig.transform.localScale, Is.EqualTo(Vector3.one));

            _appearance.Refresh(body, _set);

            Assert.That(_appearance.HasAssembly, Is.True);
            Assert.That(_view.RenderParts.BodyRenderers, Is.EqualTo(_appearance.Renderers));
            Assert.That(_appearance.Renderers.Count, Is.GreaterThanOrEqualTo(CharacterCatalogLimits.MAIN_SLOT_COUNT));
        }

        [Test]
        public void UnchangedInputs_KeepTheBodyWeaponAndGliderInstances()
        {
            MovementBody body = Body();
            _appearance.Refresh(body, _set);
            HumanoidActionInput action = new HumanoidActionInput
            {
                EquippedWeaponId = (ushort)CombatActionId.Katana,
                IsCombatMode = true
            };
            HumanoidPose pose = _view.Pose;
            pose.RefreshWeapon(action);
            pose.GlidePose.Advance(new GlideState { IsOpen = true }, false, SETTLE_SECONDS, _animation.Body.GlidePose);
            pose.Equipment.RefreshGliderWing(pose.GlidePose);
            MeshRenderer[] renderers = _rig.GetComponentsInChildren<MeshRenderer>(true);
            GliderModel wing = _rig.GetComponentInChildren<GliderModel>(true);
            Assert.That(wing, Is.Not.Null);

            _appearance.Refresh(body, _set);
            pose.RefreshWeapon(action);
            pose.Equipment.RefreshGliderWing(pose.GlidePose);

            Assert.That(_rig.GetComponentsInChildren<MeshRenderer>(true), Is.EqualTo(renderers));
            Assert.That(_rig.GetComponentInChildren<GliderModel>(true), Is.SameAs(wing));
            Assert.That(pose.Equipment.IsHoldingWeapon, Is.False);
            Assert.That(pose.Equipment.TryGetGuard(out _, out _), Is.False);
        }

        [Test]
        public void SceneTeardown_AllowsRepeatedCleanupAndKeepsTheSharedAssets()
        {
            _appearance.Refresh(Body(), _set);
            HumanoidPose pose = _view.Pose;
            pose.RefreshWeapon(new HumanoidActionInput { EquippedWeaponId = (ushort)CombatActionId.Katana, IsCombatMode = true });
            pose.GlidePose.Advance(new GlideState { IsOpen = true }, false, SETTLE_SECONDS, _animation.Body.GlidePose);
            pose.Equipment.RefreshGliderWing(pose.GlidePose);
            Mesh sharedMesh = _appearance.Renderers[0].GetComponent<MeshFilter>().sharedMesh;

            Object.DestroyImmediate(_root);

            Assert.DoesNotThrow(() => _view.Destroy());
            Assert.DoesNotThrow(() => _view.Destroy());
            Assert.DoesNotThrow(() => _appearance.Destroy());
            Assert.DoesNotThrow(() => _appearance.Destroy());
            Assert.That(pose.Equipment.TryGetHeldPiece(out _, out _), Is.False);
            Assert.That(_view.ExistsInScene, Is.False);
            Assert.That(_appearance.HasAssembly, Is.False);
            Assert.That(sharedMesh != null, Is.True);
            Assert.That(_material != null, Is.True);
            Assert.That(_animation.Body.GlidePose.Model != null, Is.True);
        }

        [Test]
        public void BowPiecesAndStrings_AreRegisteredWhilePhaseVisibilityKeepsTheComposition()
        {
            _appearance.Refresh(Body(), _set);
            CombatActionState state = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.Bow,
                PhaseIndex = (byte)CombatActionPhase.Draw
            };
            HumanoidActionInput action = _mobActionInputReader.ActionInputOf(state, (ushort)CombatActionId.Bow, isBow: true);
            HumanoidPose pose = _view.Pose;
            pose.RefreshWeapon(action);
            int weaponParts = 0;

            foreach (CombatantRenderPart part in _view.RenderParts.Items)
            {
                if (part.Kind == RenderPartKind.Weapon)
                    weaponParts++;
            }

            WeaponVisualCatalog weapons = Load<WeaponVisualCatalog>(WEAPONS_PATH);
            Assert.That(weapons.TryGetWeapon((ushort)CombatActionId.Bow, out WeaponVisual bow), Is.True);
            const int STRING_SEGMENTS = 2;
            Assert.That(weaponParts, Is.EqualTo(bow.Pieces.Count + STRING_SEGMENTS));
            Assert.That(_view.RenderParts.Items.Count, Is.EqualTo(_rig.GetComponentsInChildren<Renderer>(true).Length));
            uint revision = _view.RenderParts.Revision;

            state.PhaseIndex = (byte)CombatActionPhase.Release;
            pose.RefreshWeapon(_mobActionInputReader.ActionInputOf(state, (ushort)CombatActionId.Bow, isBow: true));

            Assert.That(_view.RenderParts.Revision, Is.EqualTo(revision));
            Assert.That(_view.RenderParts.BodyRenderers, Is.EqualTo(_appearance.Renderers));
            Object.DestroyImmediate(_root);
            _view.Destroy();
            _appearance.Destroy();
            Assert.That(_view.RenderParts.Items, Is.Empty);
        }

        [Test]
        public void ClosedView_StaysClosedWhileTheNetworkObjectStillExists()
        {
            Assert.That(_view.ExistsInScene, Is.True);

            _view.Destroy();
            Assert.DoesNotThrow(() => _view.Update(0));

            Assert.That(_view.ExistsInScene, Is.False);
            Assert.That(_rig != null, Is.True);
            Assert.That(_view.VisibleBody, Is.Null);
            Assert.That(_view.TryGetVisibleActionDefinition(out _, out _), Is.False);
        }

        private MovementBody Body()
        {
            return new MovementBody { Height = CharacterRigConstants.SHAPE_HEIGHT };
        }

        private T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);

            return asset;
        }
    }
}
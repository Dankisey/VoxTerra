using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Combat.Scatter;
using _Project.Code.Client.Presentation.Combat.Zones;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Prediction;
using _Project.Code.Shared.World;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ActionVisualPoolTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const float LIFETIME_SECONDS = 1f;
        private const uint SEED = 1u;

        private GameObject _root;
        private GameObject _prefab;
        private GameObjectPool _pool;
        private ActionVisualPlayer _player;
        private CharacterView _character;
        private PrefabActionVisualData _visual;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        [SetUp]
        public void SetUp()
        {
            _pool = new GameObjectPool(new PreloadedAssetsLoader());
            _player = new ActionVisualPlayer(null, null, _pool, null,
                areaMeshDependency: _testComposition.Get<AreaMesh>(),
                blockPropertiesDependency: _testComposition.Get<BlockProperties>(),
                scatterLaunchDependency: _testComposition.Get<ScatterLaunch>(),
                seededFractionDependency: _testComposition.Get<SeededFraction>(),
                sparkMeshDependency: _testComposition.Get<SparkMesh>()
            );
            _prefab = new GameObject("Action visual prefab");
            _root = new GameObject("Action visual character");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            Assert.That(model, Is.Not.Null);
            Assert.That(definition, Is.Not.Null);
            Object.Instantiate(model, _root.transform, false);
            CreatureRigView rig = _testComposition.AddComponent<CreatureRigView>(_root);
            rig.Bind(definition);
            PlayerNetworkBridge bridge = _testComposition.AddComponent<PlayerNetworkBridge>(_root);
            _character = new CharacterView(rig, new PlayerPresentationReader(null, null,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                    combatModeRulesDependency: _testComposition.Get<CombatModeRules>(),
                    playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>()
                ), bridge, null, null, null, null, null, null,
                actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(),
                actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>(),
                bodyZoneMeshesDependency: _testComposition.Get<BodyZoneMeshes>(),
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                bowAimDependency: _testComposition.Get<BowAim>(),
                bowMotionDependency: _testComposition.Get<BowMotion>(),
                characterRigConstantsDependency: _testComposition.Get<CharacterRigConstants>(),
                climbHoldFinderDependency: _testComposition.Get<ClimbHoldFinder>(),
                climbHoldSeparatorDependency: _testComposition.Get<ClimbHoldSeparator>(),
                climbLimbCycleDependency: _testComposition.Get<ClimbLimbCycle>(),
                climbPoseBonesDependency: _testComposition.Get<ClimbPoseBones>(),
                climbPoseProgressDependency: _testComposition.Get<ClimbPoseProgress>(),
                climbTrackPhaseReaderDependency: _testComposition.Get<ClimbTrackPhaseReader>(),
                climbTransitionDependency: _testComposition.Get<ClimbTransition>(),
                combatantHeadTopDependency: _testComposition.Get<CombatantHeadTop>(),
                combatantTorsoBoneDependency: _testComposition.Get<CombatantTorsoBone>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                gripReachFactoryDependency: _testComposition.Get<GripReachFactory>(),
                handBonePickerDependency: _testComposition.Get<HandBonePicker>(),
                humanoidLayerOrderFactoryDependency: _testComposition.Get<HumanoidLayerOrderFactory>(),
                humanoidLayerOrderValidatorDependency: _testComposition.Get<HumanoidLayerOrderValidator>(),
                lookDirectionDependency: _testComposition.Get<LookDirection>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                overhangClearanceDependency: _testComposition.Get<OverhangClearance>(),
                partTurnDependency: _testComposition.Get<PartTurn>(),
                projectileLaunchPointDependency: _testComposition.Get<ProjectileLaunchPoint>(),
                torsoTurnDependency: _testComposition.Get<TorsoTurn>(),
                visibleActionDefinitionFinderDependency: _testComposition.Get<VisibleActionDefinitionFinder>(),
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                wallGripDependency: _testComposition.Get<WallGrip>(),
                armReachLimiterDependency: _testComposition.Get<ArmReachLimiter>(),
                climbHoldBlenderDependency: _testComposition.Get<ClimbHoldBlender>(),
                dodgePoseDependency: _testComposition.Get<DodgePose>(),
                footCadenceDependency: _testComposition.Get<FootCadence>(),
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>()
            );
            ActionVisualPoint point = new ActionVisualPoint(CreatureBone.RightHand, Vector3.forward);
            _visual = new PrefabActionVisualData(point, _prefab, LIFETIME_SECONDS);
        }

        [TearDown]
        public void TearDown()
        {
            _player.Clear();
            _pool.Dispose();
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_prefab);
        }

        [Test]
        public void ExpiredPrefab_ReturnsToThePoolAndTheNextVisualReusesIt()
        {
            GameObjectLease initial = _pool.Rent(_prefab);
            GameObject instance = initial.Instance;
            initial.Dispose();
            _player.Show(_visual, _character, SEED);
            Assert.That(instance.activeSelf, Is.True);
            Assert.That(_character.TryGetPointNearBone(_visual.Point.Bone, _visual.Point.Offset, out Vector3 position, out Quaternion rotation), Is.True);
            Assert.That(instance.transform.position, Is.EqualTo(position));
            Assert.That(instance.transform.rotation, Is.EqualTo(rotation));
            _player.Advance(LIFETIME_SECONDS);

            Assert.That(instance != null, Is.True);
            Assert.That(instance.activeSelf, Is.False);
            _player.Show(_visual, _character, SEED);
            Assert.That(instance.activeSelf, Is.True);
            _player.Clear();
            Assert.That(instance.activeSelf, Is.False);
        }

        [Test]
        public void Clear_ReturnsActivePrefabsWithoutDuplicatingThemOnRepeatedCleanup()
        {
            GameObjectLease initial = _pool.Rent(_prefab);
            GameObject instance = initial.Instance;
            initial.Dispose();
            _player.Show(_visual, _character, SEED);
            _player.Clear();
            _player.Clear();
            GameObjectLease reused = _pool.Rent(_prefab);
            GameObjectLease other = _pool.Rent(_prefab);

            Assert.That(reused.Instance, Is.SameAs(instance));
            Assert.That(other.Instance, Is.Not.SameAs(instance));
            reused.Dispose();
            other.Dispose();
        }
    }
}

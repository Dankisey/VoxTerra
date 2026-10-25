using System;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using FishNet.Object;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEditor;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Tests.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Client.Presentation.Combat.Weapons;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileRestPresentationTests
    {
        private const uint SOURCE_ID = 30u;
        private const uint KEY = 75u;
        private const uint SURFACE_ID = 40u;
        private const uint UNTIL_TICK = 700u;
        private const float MESH_HEIGHT = 1f;
        private const float MESH_WIDTH = 0.1f;
        private const float HALF = 0.5f;
        private const float EMBED_DEPTH = 0.38f;
        private const float TIP_OFFSET = MESH_HEIGHT - EMBED_DEPTH;
        private const float POSITION_TOLERANCE = 0.0001f;

        private Mesh _mesh;
        private GameObject _surface;
        private ProjectileDefinition _definition;
        private CreatureRigDefinition _rigDefinition;
        private CombatCatalog _combatCatalog;
        private CombatVisualCatalog _visualCatalog;
        private MobVisualCatalog _mobCatalog;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly ProjectileMotion _projectileMotion;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ProjectileRestPresentationTests()
        {
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
            _projectileMotion = _testComposition.Get<ProjectileMotion>();
        }

        [SetUp]
        public void SetUp()
        {
            _mesh = Object.Instantiate(Resources.GetBuiltinResource<Mesh>("Cube.fbx"));
            Vector3[] vertices = _mesh.vertices;

            for (int index = 0; index < vertices.Length; index++)
            {
                Vector3 vertex = vertices[index];
                vertices[index] = new Vector3(vertex.x * MESH_WIDTH, (vertex.y + HALF) * MESH_HEIGHT, vertex.z * MESH_WIDTH);
            }

            _mesh.vertices = vertices;
            _mesh.RecalculateBounds();
        }

        [TearDown]
        public void TearDown()
        {
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == _mesh)
                    Object.DestroyImmediate(filter.gameObject);
            }

            Object.DestroyImmediate(_surface);
            Object.DestroyImmediate(_mesh);
            Object.DestroyImmediate(_visualCatalog);
            Object.DestroyImmediate(_combatCatalog);
            Object.DestroyImmediate(_definition);
            Object.DestroyImmediate(_rigDefinition);
            Object.DestroyImmediate(_mobCatalog);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SpawnOrigin_UsesContactOnlyForAReflectedProjectile(bool startsAtContact)
        {
            ProjectilePresentationService service = CreatePresentation(true);
            Vector3 contact = new(2f, 4f, -6f);
            Vector3 visibleHand = _surface.transform.GetChild(0).position;
            ProjectileVisualMessage spawn = new(
                SOURCE_ID, KEY, 2, contact, Vector3.back * 12f, -4f, 2f, startsAtContact
            );

            DeliverTo(service, "OnProjectileSpawned", spawn);

            Assert.That(VisualCount(), Is.EqualTo(1));
            AssertPosition(VisualTransform().position, startsAtContact ? contact : visibleHand);
        }

        [Test]
        public void BlockRest_StopsFlightAtItsContactUntilTheExactExpiryTick()
        {
            ProjectileView flying = CreateFlying();
            Vector3 contact = new(2f, 4f, -6f);
            ProjectileRestMessage rest = RestAt(contact, Vector3.forward);
            flying.StartFrom(new Vector3(100f, 20f, 30f), 5f);

            flying.ApplyRest(rest, null, null);
            flying.Advance(10f, null, UNTIL_TICK - 1u);
            bool hasExpiredEarly = flying.IsFinishedAt(UNTIL_TICK - 1u);

            Transform visual = VisualTransform();
            AssertPosition(visual.position, contact - Vector3.forward * TIP_OFFSET);
            AssertPosition(visual.up, Vector3.forward);
            Assert.That(hasExpiredEarly, Is.False);
            flying.Advance(0.001f, null, UNTIL_TICK);

            Assert.That(flying.IsFinishedAt(UNTIL_TICK), Is.True);
        }

        [Test]
        public void HeadRest_TurnsWithTheHeadBone_NotOnlyWithTheBody()
        {
            ProjectileView flying = CreateFlying();
            _surface = new GameObject("ProjectileRestTestSurface");
            Transform head = new GameObject("Head").transform;
            head.SetParent(_surface.transform, false);
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            Vector3 localPosition = new(0f, 1.6f, 0.3f);
            Vector3 localDirection = Vector3.back;
            ProjectileRestMessage rest = new(
                SOURCE_ID, KEY, 2, localPosition, localDirection,
                UNTIL_TICK, SURFACE_ID, localPosition, localDirection
            );
            flying.ApplyRest(rest, _surface.transform, head);
            Transform visual = VisualTransform();
            Vector3 offsetFromHead = head.InverseTransformPoint(visual.position);

            head.localRotation = Quaternion.Euler(0f, 60f, 0f);
            flying.Advance(0.25f, null, UNTIL_TICK - 1u);
            flying.FollowRest(_surface.transform);

            AssertPosition(visual.position, head.TransformPoint(offsetFromHead));
            AssertPosition(visual.up, head.rotation * Vector3.back);
        }

        [Test]
        public void BodyRest_FollowsVisibleTranslationAndRotationWithoutScalingTheAnchor()
        {
            ProjectileView flying = CreateFlying();
            _surface = new GameObject("ProjectileRestTestSurface");
            _surface.transform.position = new Vector3(1f, 2f, 3f);
            _surface.transform.localScale = new Vector3(3f, 2f, 4f);
            Vector3 localPosition = new(0.5f, 1.25f, -0.25f);
            Vector3 localDirection = Vector3.forward;
            ProjectileRestMessage rest = new(
                SOURCE_ID, KEY, 2, _surface.transform.position + localPosition, localDirection,
                UNTIL_TICK, SURFACE_ID, localPosition, localDirection
            );
            flying.ApplyRest(rest, _surface.transform, null);
            _surface.transform.position = new Vector3(-5f, 4f, 7f);
            _surface.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            flying.Advance(0.25f, null, UNTIL_TICK - 1u);
            flying.FollowRest(_surface.transform);

            Vector3 direction = _surface.transform.rotation * localDirection;
            Vector3 contact = _surface.transform.position + _surface.transform.rotation * localPosition;
            Transform visual = VisualTransform();
            AssertPosition(visual.position, contact - direction * TIP_OFFSET);
            AssertPosition(visual.up, direction);
            Assert.That(flying.SurfaceNetworkId, Is.EqualTo(SURFACE_ID));
        }

        [Test]
        public void RestingArrow_FollowsTheBodyPoseOfThisFrame_InLateTick()
        {
            ProjectilePresentationService service = CreatePresentation(true);
            Transform body = _surface.transform;
            Vector3 localPosition = new(0.2f, 1.2f, 0.1f);
            ProjectileRestMessage rest = new(
                SOURCE_ID + 1u, KEY, 2, body.position + localPosition, Vector3.forward,
                UNTIL_TICK, SOURCE_ID, localPosition, Vector3.forward
            );
            DeliverTo(service, "OnProjectileRested", rest);

            body.SetPositionAndRotation(new Vector3(5f, 1f, -2f), Quaternion.Euler(0f, 90f, 0f));
            bool isLateTickable = Array.Exists(typeof(ProjectilePresentationService).GetInterfaces(), type => type.Name == "ILateTickable");
            Assert.That(isLateTickable, Is.True, "Stuck arrows must follow bodies after their pose in LateTick");
            typeof(ProjectilePresentationService).GetMethod("LateTick").Invoke(service, null);

            Vector3 direction = body.rotation * Vector3.forward;
            Vector3 tip = body.position + body.rotation * localPosition + direction * EMBED_DEPTH;
            Transform visual = VisualTransform();
            AssertPosition(visual.position + visual.up * MESH_HEIGHT, tip);
        }

        [Test]
        public void DuplicateSpawnAfterRest_DoesNotRestartTheFlight()
        {
            ProjectileView flying = CreateFlying();
            Vector3 contact = new(2f, 4f, -6f);
            flying.ApplyRest(RestAt(contact, Vector3.forward), null, null);

            flying.Apply(new ProjectileVisualMessage(
                SOURCE_ID, KEY, 2, new Vector3(100f, 20f, 30f), Vector3.up * 30f, -9f, 5f
            ));
            flying.Advance(1f, null, UNTIL_TICK - 1u);
            flying.FollowRest(null);

            AssertPosition(VisualTransform().position, contact - Vector3.forward * TIP_OFFSET);
        }

        [Test]
        public void TemporarilyMissingBody_KeepsTheLastRestPoseUntilTheServerCancelsIt()
        {
            ProjectileView flying = CreateFlying();
            _surface = new GameObject("ProjectileRestTestSurface");
            _surface.transform.position = new Vector3(1f, 2f, 3f);
            ProjectileRestMessage rest = new(
                SOURCE_ID, KEY, 2, _surface.transform.position, Vector3.forward,
                UNTIL_TICK, SURFACE_ID, Vector3.zero, Vector3.forward
            );
            flying.ApplyRest(rest, _surface.transform, null);
            Vector3 lastPosition = VisualTransform().position;

            flying.Advance(5f, null, UNTIL_TICK - 1u);
            bool hasExpired = flying.IsFinishedAt(UNTIL_TICK - 1u);
            flying.FollowRest(null);

            Assert.That(hasExpired, Is.False);
            AssertPosition(VisualTransform().position, lastPosition);
        }

        [Test]
        public void RestWithoutAnExistingFlight_CreatesOneVisualAndIgnoresAnOldSpawn()
        {
            ProjectilePresentationService service = CreatePresentation();
            Vector3 contact = new(2f, 4f, -6f);
            ProjectileRestMessage rest = RestAt(contact, Vector3.forward);

            DeliverTo(service, "OnProjectileRested", rest);
            DeliverTo(service, "OnProjectileRested", rest);
            DeliverTo(service, "OnProjectileSpawned", new ProjectileVisualMessage(
                SOURCE_ID, KEY, 2, new Vector3(100f, 20f, 30f), Vector3.up * 30f, -9f, 5f
            ));

            Assert.That(VisualCount(), Is.EqualTo(1));
            AssertPosition(VisualTransform().position, contact - Vector3.forward * TIP_OFFSET);
        }

        [Test]
        public void RestWithEqualPredictionKeysOfTwoShooters_CreatesSeparateVisuals()
        {
            ProjectilePresentationService service = CreatePresentation();
            ProjectileRestMessage first = RestAt(new Vector3(2f, 4f, -6f), Vector3.forward);
            ProjectileRestMessage second = new(
                SOURCE_ID + 1u, KEY, 2, new Vector3(-2f, 3f, -1f), Vector3.forward,
                UNTIL_TICK, 0u, new Vector3(-2f, 3f, -1f), Vector3.forward
            );

            DeliverTo(service, "OnProjectileRested", first);
            DeliverTo(service, "OnProjectileRested", second);
            DeliverTo(service, "OnProjectileRested", first);

            Assert.That(VisualCount(), Is.EqualTo(2));
        }

        [TestCase(BlockType.Air, 1)]
        [TestCase(BlockType.Air, 2)]
        [TestCase(BlockType.Air, 4)]
        [TestCase(BlockType.Water, 1)]
        [TestCase(BlockType.Water, 2)]
        [TestCase(BlockType.Water, 4)]
        [TestCase(BlockType.Updraft, 1)]
        [TestCase(BlockType.Updraft, 2)]
        [TestCase(BlockType.Updraft, 4)]
        public void CosmeticFlight_RepeatsSharedWaterAndAirflowTicksAtDifferentFrameRates(BlockType block, int framesPerTick)
        {
            const int TICKS = 60;
            const float GRAVITY = -12f;
            _definition = _projectileDefinitionCreator.Create(2, 30f, GRAVITY, 0.1f);
            UniformWorld world = new(block);
            float3 position = new(2f, 4f, -6f);
            float3 velocity = new(10f, -5f, 20f);
            ProjectileVisualMessage spawn = new(SOURCE_ID, KEY, 2, position, velocity, GRAVITY, 5f);
            ProjectileView flying = new(spawn, _definition, _mesh, null, projectileMotionDependency: _projectileMotion);

            for (int tick = 0; tick < TICKS - 1; tick++)
                Assert.That(
                    _projectileMotion.MoveThroughVoxels(world, _definition, isFalling: true, ref position, ref velocity, out float3 _), Is.False);

            float deltaTime = SimulationTime.TICK_DELTA / framesPerTick;

            for (int frame = 0; frame < TICKS * framesPerTick; frame++)
            {
                flying.Advance(deltaTime, world, 0u);

                Assert.That(flying.IsFinishedAt(0u), Is.False);
            }

            AssertPosition(VisualTransform().position, position);
        }

        private ProjectileView CreateFlying()
        {
            ProjectileVisualMessage spawn = new(SOURCE_ID, KEY, 2, Vector3.zero, Vector3.forward * 12f, -4f, 2f);

            return new ProjectileView(spawn, null, _mesh, null, projectileMotionDependency: _projectileMotion);
        }

        private ProjectileRestMessage RestAt(Vector3 contact, Vector3 direction)
        {
            return new ProjectileRestMessage(SOURCE_ID, KEY, 2, contact, direction, UNTIL_TICK, 0u, contact, direction);
        }

        private ProjectilePresentationService CreatePresentation(bool withVisibleShooter = false)
        {
            _definition = _projectileDefinitionCreator.Create(2, 12f, -4f, 0.1f);
            _combatCatalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                Array.Empty<AbilityDefinition>(), Array.Empty<StatusDefinition>(), Array.Empty<StatDefinition>(),
                Array.Empty<DamageTypeDefinition>(), Array.Empty<WeaponDefinition>(), new[] { _definition }, Array.Empty<ZoneDefinition>()
            ));
            _visualCatalog = ScriptableObject.CreateInstance<CombatVisualCatalog>();
            SerializedObject authoring = new(_visualCatalog);
            SerializedProperty projectiles = authoring.FindProperty(CombatVisualCatalog.PROJECTILES_FIELD);
            projectiles.arraySize = 1;
            SerializedProperty visual = projectiles.GetArrayElementAtIndex(0);
            visual.FindPropertyRelative(ProjectileVisual.PROJECTILE_FIELD).objectReferenceValue = _definition;
            visual.FindPropertyRelative(ProjectileVisual.MESH_FIELD).objectReferenceValue = _mesh;
            visual.FindPropertyRelative(ProjectileVisual.REST_EMBED_DEPTH_FIELD).floatValue = EMBED_DEPTH;
            authoring.ApplyModifiedPropertiesWithoutUndo();

            CombatantViews combatants = withVisibleShooter ? CreateVisibleShooter() : null;

            return new ProjectilePresentationService(null, null, combatants, _visualCatalog, null, _combatCatalog, null,
                bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                bodyRestPlacerDependency: _testComposition.Get<BodyRestPlacer>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                projectileMotionDependency: _projectileMotion
            );
        }

        private CombatantViews CreateVisibleShooter()
        {
            const string HAND_NAME = "ProjectileTestRightHand";
            _surface = new GameObject("ProjectileTestShooter");
            NetworkObject networkObject = _surface.AddComponent<NetworkObject>();
            GameObject hand = new(HAND_NAME);
            hand.transform.SetParent(_surface.transform, false);
            hand.transform.position = new Vector3(100f, 20f, 30f);
            _rigDefinition = ScriptableObject.CreateInstance<CreatureRigDefinition>();
            _rigDefinition.ApplyForAuthoring(
                1, "Projectile test", CreatureBone.RightHand,
                new[] { new CreatureRigSlot(CreatureBone.RightHand, HAND_NAME) }, Array.Empty<CreatureLimb>()
            );
            CreatureRigView rig = _testComposition.AddComponent<CreatureRigView>(_surface);
            rig.Bind(_rigDefinition);
            PlayerNetworkBridge bridge = _testComposition.AddComponent<PlayerNetworkBridge>(_surface);
            MethodInfo serializeBridge = typeof(NetworkBehaviour).GetMethod("SerializeComponents", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(serializeBridge, Is.Not.Null);
            serializeBridge.Invoke(bridge, new object[] { networkObject, (byte)0 });
            Contexts contexts = new();
            GameEntity entity = contexts.game.CreateEntity();
            entity.AddNetworkId(SOURCE_ID);
            bridge.LinkEntity(entity, contexts.game, null, null, _combatCatalog);
            CharacterView character = new(rig, new PlayerPresentationReader(new FixedPlayerEntity(entity), _combatCatalog,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                    combatModeRulesDependency: _testComposition.Get<CombatModeRules>(),
                    playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>()
                ), bridge, null, null, null, _combatCatalog, null, null,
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
            CharacterViewRegistry characters = new CharacterViewRegistry(null, null, null, null, null, _combatCatalog, null, null, contexts,
                actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(),
                actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>(),
                bodyZoneMeshesDependency: _testComposition.Get<BodyZoneMeshes>(),
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                bowAimDependency: _testComposition.Get<BowAim>(),
                bowMotionDependency: _testComposition.Get<BowMotion>(),
                characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                characterRigConstantsDependency: _testComposition.Get<CharacterRigConstants>(),
                climbHoldFinderDependency: _testComposition.Get<ClimbHoldFinder>(),
                climbHoldSeparatorDependency: _testComposition.Get<ClimbHoldSeparator>(),
                climbLimbCycleDependency: _testComposition.Get<ClimbLimbCycle>(),
                climbPoseBonesDependency: _testComposition.Get<ClimbPoseBones>(),
                climbPoseProgressDependency: _testComposition.Get<ClimbPoseProgress>(),
                climbTrackPhaseReaderDependency: _testComposition.Get<ClimbTrackPhaseReader>(),
                climbTransitionDependency: _testComposition.Get<ClimbTransition>(),
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                combatantHeadTopDependency: _testComposition.Get<CombatantHeadTop>(),
                combatantTorsoBoneDependency: _testComposition.Get<CombatantTorsoBone>(),
                combatModeRulesDependency: _testComposition.Get<CombatModeRules>(),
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
                playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>(),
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
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>(),
                container: new AuthoringComposition().Container
            );
            characters.Add(0, character);
            _mobCatalog = ScriptableObject.CreateInstance<MobVisualCatalog>();
            MobViewRegistry mobs = new(null, _mobCatalog, null, null, contexts, null, null, null,
                actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(),
                actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>(),
                bodyZoneMeshesDependency: _testComposition.Get<BodyZoneMeshes>(),
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                bowAimDependency: _testComposition.Get<BowAim>(),
                bowMotionDependency: _testComposition.Get<BowMotion>(),
                bowStringVisualFactoryDependency: _testComposition.Get<BowStringVisualFactory>(),
                characterProportionCalculatorDependency: _testComposition.Get<CharacterProportionCalculator>(),
                climbHoldFinderDependency: _testComposition.Get<ClimbHoldFinder>(),
                climbHoldSeparatorDependency: _testComposition.Get<ClimbHoldSeparator>(),
                climbLimbCycleDependency: _testComposition.Get<ClimbLimbCycle>(),
                climbPoseBonesDependency: _testComposition.Get<ClimbPoseBones>(),
                climbPoseProgressDependency: _testComposition.Get<ClimbPoseProgress>(),
                climbTrackPhaseReaderDependency: _testComposition.Get<ClimbTrackPhaseReader>(),
                climbTransitionDependency: _testComposition.Get<ClimbTransition>(),
                combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                combatantHeadTopDependency: _testComposition.Get<CombatantHeadTop>(),
                combatantTorsoBoneDependency: _testComposition.Get<CombatantTorsoBone>(),
                creatureActionPoseBlenderDependency: _testComposition.Get<CreatureActionPoseBlender>(),
                creatureBiteMotionDependency: _testComposition.Get<CreatureBiteMotion>(),
                creaturePoserDependency: _testComposition.Get<CreaturePoser>(),
                creatureSpeciesValidatorDependency: _testComposition.Get<CreatureSpeciesValidator>(),
                damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                gripReachFactoryDependency: _testComposition.Get<GripReachFactory>(),
                handBonePickerDependency: _testComposition.Get<HandBonePicker>(),
                heldBodyReachDependency: _testComposition.Get<HeldBodyReach>(),
                humanoidLayerOrderFactoryDependency: _testComposition.Get<HumanoidLayerOrderFactory>(),
                humanoidLayerOrderValidatorDependency: _testComposition.Get<HumanoidLayerOrderValidator>(),
                lookDirectionDependency: _testComposition.Get<LookDirection>(),
                mobActionInputReaderDependency: _testComposition.Get<MobActionInputReader>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                overhangClearanceDependency: _testComposition.Get<OverhangClearance>(),
                partTurnDependency: _testComposition.Get<PartTurn>(),
                projectileLaunchPointDependency: _testComposition.Get<ProjectileLaunchPoint>(),
                staggerPresentationRulesDependency: _testComposition.Get<StaggerPresentationRules>(),
                torsoTurnDependency: _testComposition.Get<TorsoTurn>(),
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                wallGripDependency: _testComposition.Get<WallGrip>(),
                armReachLimiterDependency: _testComposition.Get<ArmReachLimiter>(),
                boneBlenderDependency: _testComposition.Get<BoneBlender>(),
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
                seededFractionDependency: _testComposition.Get<SeededFraction>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(),
                wallLimbReachDependency: _testComposition.Get<WallLimbReach>(),
                container: new AuthoringComposition().Container
            );

            return new CombatantViews(characters, mobs);
        }

        private void DeliverTo<TMessage>(ProjectilePresentationService service, string handlerName, TMessage message)
        {
            MethodInfo handler = typeof(ProjectilePresentationService).GetMethod(handlerName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(handler, Is.Not.Null);
            handler.Invoke(service, new object[] { message, Channel.Reliable });
        }

        private int VisualCount()
        {
            int count = 0;
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == _mesh)
                    count++;
            }

            return count;
        }

        private Transform VisualTransform()
        {
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshFilter filter in filters)
            {
                if (filter.sharedMesh == _mesh)
                    return filter.transform;
            }

            Assert.Fail("Projectile visual was not created.");

            return null;
        }

        private void AssertPosition(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(POSITION_TOLERANCE));
        }

        private sealed class UniformWorld : IWorld
        {
            private readonly BlockType _block;

            public UniformWorld(BlockType block)
            {
                _block = block;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return _block;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return false;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }
    }
}

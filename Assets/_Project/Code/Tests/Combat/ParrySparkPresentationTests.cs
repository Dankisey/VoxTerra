using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Messages;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Client;
using FishNet.Object;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Tests.Characters;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ParrySparkPresentationTests
    {
        private const uint SOURCE_ID = 12u;
        private const uint TARGET_ID = 7u;
        private const uint CONTACT_TICK = 812u;
        private const int OWNER_CONNECTION_ID = 37;
        private const float HALF_REACTION = 0.5f;
        private const float POSITION_TOLERANCE = 0.0001f;

        private readonly List<GameObject> _objects = new List<GameObject>();
        private readonly List<NetworkObject> _networkObjects = new List<NetworkObject>();

        private CombatCatalog _combat;
        private CombatVisualCatalog _visuals;
        private ActionPresentationCatalog _presentation;
        private Material _material;
        private CharacterView _source;
        private ParrySparkPresentationService _sparks;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        [SetUp]
        public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatCatalog>();
            _visuals = ScriptableObject.CreateInstance<CombatVisualCatalog>();
            _presentation = ScriptableObject.CreateInstance<ActionPresentationCatalog>();
            Shader shader = Shader.Find(ShaderNames.CHARACTER_VERTEX_COLOR);
            Assert.That(shader, Is.Not.Null);
            _material = new Material(shader);

            GameObject networkRoot = CreateObject("Parry test network");
            networkRoot.SetActive(false);
            NetworkManager network = networkRoot.AddComponent<NetworkManager>();
            ClientManager client = networkRoot.AddComponent<ClientManager>();
            SetProperty(network, nameof(NetworkManager.ClientManager), client);
            SetProperty(client, nameof(ClientManager.NetworkManager), network);
            NetworkConnection owner = new NetworkConnection { ClientId = OWNER_CONNECTION_ID };
            SetProperty(owner, nameof(NetworkConnection.NetworkManager), network);
            client.Connection = owner;
            Assert.That(owner.IsLocalClient, Is.True);

            Contexts contexts = new Contexts();
            _source = CreateCharacter(contexts, SOURCE_ID, Vector3.back, owner);
            CharacterView target = CreateCharacter(contexts, TARGET_ID, Vector3.zero, null);
            CharacterViewRegistry characters = new CharacterViewRegistry(null, null, null, null, null, _combat, _presentation, null, contexts,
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
            characters.Add(0, _source);
            characters.Add(1, target);
            Assert.That(_source.IsOwner, Is.True, "The regression must cover the shooter's own hit stop.");

            _sparks = new ParrySparkPresentationService(network, _visuals, characters, _presentation, _material,
                seededFractionDependency: _testComposition.Get<SeededFraction>(),
                sparkMeshDependency: _testComposition.Get<SparkMesh>()
            );
            _sparks.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            DestroySparkObjects();
            _sparks?.Dispose();
            _sparks = null;

            foreach (NetworkObject networkObject in _networkObjects)
            {
                if (networkObject != null)
                    SetProperty(networkObject, nameof(NetworkObject.IsClientInitialized), false);
            }

            for (int index = _objects.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_objects[index]);

            _objects.Clear();
            _networkObjects.Clear();
            Object.DestroyImmediate(_material);
            Object.DestroyImmediate(_presentation);
            Object.DestroyImmediate(_visuals);
            Object.DestroyImmediate(_combat);
        }

        [Test]
        public void ReflectedProjectile_ShowsSparksWithoutSourcePushOrOwnerHitStop()
        {
            CombatParryMessage message = Message(false);

            Deliver(message);

            AssertSourceReaction(false);
            AssertSparkContact(message.Position);
        }

        [Test]
        public void DefaultMeleeParry_ShowsSparksWithSourcePushAndOwnerHitStop()
        {
            CombatParryMessage message = new CombatParryMessage(TARGET_ID, SOURCE_ID, Vector3.up, CONTACT_TICK);

            Deliver(message);

            AssertSourceReaction(true);
            AssertSparkContact(message.Position);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PredictionThenConfirmation_ShowsOneSparkBurst(bool reactsOnSource)
        {
            CombatParryMessage message = Message(reactsOnSource);

            _sparks.PredictParry(message);
            Deliver(message);

            AssertSourceReaction(reactsOnSource);
            AssertSparkContact(message.Position);
        }

        private GameObject CreateObject(string name)
        {
            GameObject gameObject = new GameObject(name);
            _objects.Add(gameObject);

            return gameObject;
        }

        private CharacterView CreateCharacter(Contexts contexts, uint networkId, Vector3 position, NetworkConnection owner)
        {
            GameObject root = CreateObject("Parry test character " + networkId);
            root.transform.position = position;
            NetworkObject networkObject = root.AddComponent<NetworkObject>();
            _networkObjects.Add(networkObject);
            CreatureRigView rig = _testComposition.AddComponent<CreatureRigView>(root);
            PlayerNetworkBridge bridge = _testComposition.AddComponent<PlayerNetworkBridge>(root);
            MethodInfo serialize = typeof(NetworkBehaviour).GetMethod("SerializeComponents", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(serialize, Is.Not.Null);
            serialize.Invoke(bridge, new object[] { networkObject, (byte)0 });
            GameEntity entity = contexts.game.CreateEntity();
            entity.AddNetworkId(networkId);
            bridge.LinkEntity(entity, contexts.game, null, null, _combat);

            // Set ownership after linking so prediction and network callbacks do not start.
            if (owner != null)
            {
                entity.isLocalPlayer = true;
                SetProperty(networkObject, nameof(NetworkObject.Owner), owner);
                SetProperty(networkObject, nameof(NetworkObject.IsClientInitialized), true);
                Assert.That(networkObject.IsClientOnlyInitialized, Is.True);
            }

            return new CharacterView(rig, new PlayerPresentationReader(new FixedPlayerEntity(entity), _combat,
                    characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(),
                    combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(),
                    combatModeRulesDependency: _testComposition.Get<CombatModeRules>(),
                    playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>()
                ), bridge, null, null, null, _combat, _presentation, null,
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
        }

        private CombatParryMessage Message(bool reactsOnSource)
        {
            return new CombatParryMessage(TARGET_ID, SOURCE_ID, Vector3.up, CONTACT_TICK, reactsOnSource);
        }

        private void Deliver(CombatParryMessage message)
        {
            MethodInfo handler = typeof(ParrySparkPresentationService).GetMethod("OnParryReceived", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(handler, Is.Not.Null);
            handler.Invoke(_sparks, new object[] { message, Channel.Reliable });
        }

        private void AssertSourceReaction(bool expected)
        {
            float now = Time.unscaledTime;
            float reactionPeak = now + _presentation.Feedback.ReactionSeconds * HALF_REACTION;
            bool hasPush = _source.TryGetDamageReaction(reactionPeak, out Vector3 direction, out float leanDegrees);

            Assert.That(hasPush, Is.EqualTo(expected));
            Assert.That(_source.IsHitStopped(now), Is.EqualTo(expected));

            if (expected)
            {
                Assert.That(direction, Is.EqualTo(Vector3.back));
                Assert.That(leanDegrees, Is.GreaterThan(0f));
            }
        }

        private void AssertSparkContact(Vector3 position)
        {
            int count = 0;

            foreach (MeshRenderer renderer in SparkRenderers())
            {
                count++;
                Assert.That(Vector3.Distance(renderer.transform.position, position), Is.LessThan(POSITION_TOLERANCE));
            }

            Assert.That(count, Is.EqualTo(_visuals.ParrySparks.Count));
        }

        private List<MeshRenderer> SparkRenderers()
        {
            List<MeshRenderer> sparks = new List<MeshRenderer>();

            if (_material == null)
                return sparks;

            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshRenderer renderer in renderers)
            {
                if (renderer.sharedMaterial == _material)
                    sparks.Add(renderer);
            }

            return sparks;
        }

        private void DestroySparkObjects()
        {
            if (_sparks == null)
                return;

            FieldInfo burstsField = typeof(ParrySparkPresentationService).GetField(ParrySparkPresentationService.BURSTS_FIELD, BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo rootField = typeof(SparkBurst).GetField(SparkBurst.ROOT_FIELD, BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo meshField = typeof(ParrySparkPresentationService).GetField(ParrySparkPresentationService.MESH_FIELD, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(burstsField, Is.Not.Null);
            Assert.That(rootField, Is.Not.Null);
            Assert.That(meshField, Is.Not.Null);
            List<SparkBurst> bursts = (List<SparkBurst>)burstsField.GetValue(_sparks);

            foreach (SparkBurst burst in bursts)
                Object.DestroyImmediate((GameObject)rootField.GetValue(burst));

            bursts.Clear();
            Object.DestroyImmediate((Mesh)meshField.GetValue(_sparks));
            meshField.SetValue(_sparks, null);
        }

        private void SetProperty(object target, string name, object value)
        {
            PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            Assert.That(property, Is.Not.Null);
            property.SetValue(target, value);
        }
    }
}

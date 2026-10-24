using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Combat.Triggers;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Targeting;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Bridges;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Combat.Defaults;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Aiming;
using _Project.Code.Shared.Combat.Validation;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.Net.Prediction;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class KatanaHitPredictionTests
    {
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const uint TARGET_ID = 5u;
        private const byte WHOLE_BODY = 0;
        private const float FULL_DAMAGE = 1f;
        private const BindingFlags PRIVATE_INSTANCE = BindingFlags.NonPublic | BindingFlags.Instance;
        private const uint ACTION_START = 10u;
        private const int WINDUP_TICKS = 3;
        private const int ACTIVE_TICKS = 4;
        private const int CUT_DELAY = 1;
        private const ushort TEST_ACTION_ID = 501;

        private CombatCatalog _catalog;
        private GameContext _game;
        private KatanaHitPredictor _predictor;
        private readonly CombatActionDefinition.CombatActionDefinitionCreator _combatActionDefinitionCreator;
        private readonly CombatCatalogDefaults _combatCatalogDefaults;
        private readonly CombatHitQuery _combatHitQuery;
        private readonly CombatTargetingModules _combatTargetingModules;
        private readonly ReplicatedChangeApplier _replicatedChangeApplier;
        private readonly ReplicatedComponentCatalog _replicatedComponentCatalog;
        private readonly CombatTargetLimitValidator _combatTargetLimitValidator;
        private readonly LivingEntityFinder _livingEntityFinder;
        private readonly ProjectileLaunchPoint _projectileLaunchPoint;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public KatanaHitPredictionTests()
        {
            _combatTargetLimitValidator = _testComposition.Get<CombatTargetLimitValidator>();
            _livingEntityFinder = _testComposition.Get<LivingEntityFinder>();
            _projectileLaunchPoint = _testComposition.Get<ProjectileLaunchPoint>();
            _combatActionDefinitionCreator = _testComposition.Get<CombatActionDefinition.CombatActionDefinitionCreator>();
            _combatCatalogDefaults = _testComposition.Get<CombatCatalogDefaults>();
            _combatHitQuery = _testComposition.Get<CombatHitQuery>();
            _combatTargetingModules = _testComposition.Get<CombatTargetingModules>();
            _replicatedChangeApplier = _testComposition.Get<ReplicatedChangeApplier>();
            _replicatedComponentCatalog = _testComposition.Get<ReplicatedComponentCatalog>();
        }

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(_combatCatalogDefaults.CreateBaseline());
            _game = new Contexts().game;
            _predictor = CreatePredictor(_combatTargetingModules);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [TestCase(true, true, true)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        public void RegisteredStrikeTargeting_UsesTheModuleContract(bool hasStrikeVolume, bool hasVolume, bool expected)
        {
            CombatHitShapeDefinition volume = hasVolume ? CutVolume() : null;
            TestStrikeTargeting targeting = new TestStrikeTargeting(volume);
            CombatTargetingModules modules = new CombatTargetingModules(modules: new CombatTargetingModule[] { new TestStrikeTargetingModule(hasStrikeVolume) });
            KatanaHitPredictor predictor = CreatePredictor(modules);
            ActionInstructionData instruction = CutInstruction(targeting);
            uint cutTick = ACTION_START + WINDUP_TICKS + CUT_DELAY;

            bool isCut = TryPredictCutAt(predictor, instruction, cutTick, out CombatHitShapeDefinition actual);

            Assert.That(isCut, Is.EqualTo(expected));

            if (expected)
                Assert.That(actual, Is.SameAs(volume));
        }

        [TestCase(13u, false)]
        [TestCase(14u, true)]
        [TestCase(15u, false)]
        public void KnownStrikeTargeting_PreservesTheDelayedCutTick(uint tick, bool expected)
        {
            CombatHitShapeDefinition volume = CutVolume();
            ActionInstructionData instruction = CutInstruction(new StrikeVolumeCombatTargetingData(volume));

            Assert.That(TryPredictCutAt(_predictor, instruction, tick, out CombatHitShapeDefinition actual), Is.EqualTo(expected));
            Assert.That(actual, Is.SameAs(volume));
        }

        [TestCase(12u, false)]
        [TestCase(13u, true)]
        [TestCase(16u, true)]
        [TestCase(17u, false)]
        public void KnownStrikeTargeting_PreservesTheWholePhaseCutTicks(uint tick, bool expected)
        {
            CombatHitShapeDefinition volume = CutVolume();
            ActionInstructionData instruction = new ActionInstructionData(
                new WholePhaseActionTriggerData(ActionTriggerPhase.Active),
                new StrikeVolumeCombatTargetingData(volume)
            );

            Assert.That(TryPredictCutAt(_predictor, instruction, tick, out CombatHitShapeDefinition actual), Is.EqualTo(expected));
            Assert.That(actual, Is.SameAs(volume));
        }

        [Test]
        public void MissingInstruction_DoesNotPredictACut()
        {
            Assert.That(TryPredictCutAt(_predictor, null, ACTION_START, out CombatHitShapeDefinition volume), Is.False);
            Assert.That(volume, Is.Null);
        }

        [Test]
        public void TargetingWithoutAStrikeVolume_DoesNotPredictACut()
        {
            CombatTargetingData[] targetings =
            {
                null,
                new SelfCombatTargetingData(),
                new TestStrikeTargeting(CutVolume()),
                new StrikeVolumeCombatTargetingData(null)
            };

            foreach (CombatTargetingData targeting in targetings)
            {
                ActionInstructionData instruction = CutInstruction(targeting);

                Assert.That(TryPredictCutAt(_predictor, instruction, ACTION_START + WINDUP_TICKS + CUT_DELAY, out CombatHitShapeDefinition volume), Is.False);
                Assert.That(volume, Is.Null);
            }
        }

        [TestCase(BAT_PATH, 1.2f, 0.3f, 0f, 0f, false)]
        [TestCase(BAT_PATH, 0f, 0.3f, -1.2f, 90f, false)]
        [TestCase(BAT_PATH, 0f, 0.3f, 0f, 0f, true)]
        [TestCase(BAT_PATH, 0.45f, 0.4f, 0f, 90f, true)]
        [TestCase(BAT_PATH, 0.3f, 0.6f, 0f, 0f, false)]
        [TestCase(WOLF_PATH, 0f, 0.9f, 1.25f, 0f, true)]
        public void PredictedHit_MatchesTheServerBody(string path, float x, float y, float z, float yawDegrees, bool expectedHit)
        {
            MobSpeciesDefinition species = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(path);
            Assert.That(species, Is.Not.Null);
            quaternion rotation = quaternion.RotateY(math.radians(yawDegrees));
            GameEntity target = _game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddCapsuleShape(species.Radius, species.Height);
            target.AddRotation(rotation);
            target.AddBodyHitbox(species.Hitbox);
            CombatHitShape attack = Sphere(new float3(x, y, z));
            List<CombatHitShape> serverBody = new List<CombatHitShape>();
            species.Hitbox.AddZonesTo(serverBody, float3.zero, rotation, WHOLE_BODY, FULL_DAMAGE);
            bool serverHit = _combatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, serverBody), out _);

            Assert.That(serverHit, Is.EqualTo(expectedHit), "Check server shape from asset");
            Assert.That(PredictGeometry(attack, new TargetView(species.Radius, species.Height)), Is.EqualTo(serverHit),
                "Katana cosmetics must not replace BodyHitbox with the movement capsule");
        }

        [Test]
        public void MissingBodyHitbox_UsesTheMovementCapsule()
        {
            GameEntity target = _game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddCapsuleShape(0.4f, 1.9f);
            target.AddRotation(quaternion.identity);

            Assert.That(PredictGeometry(Sphere(new float3(0f, 1.5f, 0f)), new TargetView(0.4f, 1.9f)), Is.True);
        }

        [Test]
        public void Prediction_UsesTheViewFeetWhenTheMirrorPositionDiffers()
        {
            float3 mirrorFeet = new float3(20f, 0f, 0f);
            float3 viewFeet = new float3(3f, 0f, 0f);
            GameEntity target = _game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddPosition(mirrorFeet);
            target.AddRotation(quaternion.identity);
            target.AddBodyHitbox(new BodyHitbox(0.4f, 1.9f));
            TargetView view = new TargetView(0.4f, 1.9f, viewFeet);

            Assert.That(PredictGeometry(Sphere(viewFeet + new float3(0f, 1.5f, 0f)), view), Is.True);
            Assert.That(PredictGeometry(Sphere(mirrorFeet + new float3(0f, 1.5f, 0f)), view), Is.False);
        }

        [TestCase(false, 0f)]
        [TestCase(false, 90f)]
        [TestCase(true, 0f)]
        [TestCase(true, 90f)]
        public void LyingPlayerPrediction_MatchesTheRecordedAndReplicatedBody(bool isGliding, float yawDegrees)
        {
            const uint TICK = 100u;
            const float RADIUS = 0.4f;
            const float HEIGHT = 1.9375f;
            const float FULL_HEALTH = 100f;

            MovementSettings movement = AssetDatabase.LoadAssetAtPath<MovementSettings>(MOVEMENT_PATH);
            Contexts serverContexts = new Contexts();
            serverContexts.game.SetSimulationTick((int)TICK);
            quaternion rotation = quaternion.RotateY(math.radians(yawDegrees));
            float3 feet = new float3(2f, 1f, 3f);
            GameEntity server = serverContexts.game.CreateEntity();
            server.isPlayer = true;
            server.AddNetworkId(TARGET_ID);
            server.AddPosition(feet);
            server.AddRotation(rotation);
            server.AddCapsuleShape(RADIUS, HEIGHT);
            server.AddHealth(FULL_HEALTH, FULL_HEALTH);
            server.isSwimming = isGliding == false;
            server.AddGlide(new GlideState { IsOpen = isGliding });
            new ResolvePlayerHitboxesSystem(serverContexts, movement).Execute();
            CombatHistory history = new CombatHistory();
            new RecordCombatHistorySystem(serverContexts, history, _catalog, combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>()).Execute();
            Assert.That(history.TryGetPose(TICK, TARGET_ID, out CombatHistoryPose past), Is.True);

            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(_replicatedComponentCatalog);

            try
            {
                tracker.Track(server);
                ReplicationWriter packet = new ReplicationWriter();
                tracker.WriteEverything(packet);
                GameEntity mirror = _game.CreateEntity();
                mirror.AddNetworkId(TARGET_ID);
                mirror.AddRotation(rotation);
                _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, _replicatedComponentCatalog, _replicatedChangeApplier.NothingSkipped);
                Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(past.Hitbox));
                List<CombatHitShape> recordedZones = new List<CombatHitShape>();
                past.Hitbox.AddZonesTo(recordedZones, past.Position, past.Rotation, WHOLE_BODY, FULL_DAMAGE);
                TargetView view = new TargetView(RADIUS, HEIGHT, feet);
                float3[] localPoints = { past.Hitbox.Torso.Center, past.Hitbox.Head.Center, movement.PlayerHitbox.Head.Center };

                for (int index = 0; index < localPoints.Length; index++)
                {
                    CombatHitShape attack = Sphere(feet + math.mul(rotation, localPoints[index]));
                    bool serverHit = _combatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, recordedZones), out _);
                    bool expectedHit = index < 2;

                    Assert.That(serverHit, Is.EqualTo(expectedHit), "Lying torso/head are hit; standing head is not");
                    Assert.That(PredictGeometry(attack, view), Is.EqualTo(serverHit));
                }
            }
            finally
            {
                tracker.Stop();
                serverContexts.game.DestroyAllEntities();
            }
        }

        [TestCase(0f, true, false, true, true)]
        [TestCase(90f, true, false, true, true)]
        [TestCase(0f, true, false, false, false)]
        [TestCase(90f, true, false, false, false)]
        [TestCase(0f, true, true, true, false)]
        [TestCase(0f, true, true, false, true)]
        [TestCase(0f, false, false, true, false)]
        [TestCase(0f, false, false, false, true)]
        public void GoblinSwimmingPrediction_UsesTheHitboxResolvedByTheServerAndReplicatedToTheClient(
            float yawDegrees, bool isSwimming, bool hasAction, bool atLyingTorso, bool expectedHit)
        {
            MobSpeciesDefinition goblin = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(GOBLIN_PATH);
            Assert.That(goblin, Is.Not.Null);
            Assert.That(goblin.SwimmingHitboxPivotHeight, Is.EqualTo(1.1f));
            Contexts serverContexts = new Contexts();
            MobSettings settings = ScriptableObject.CreateInstance<MobSettings>();
            settings.AddSpeciesForAuthoring(goblin);
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(_replicatedComponentCatalog);

            try
            {
                quaternion rotation = quaternion.RotateY(math.radians(yawDegrees));
                GameEntity server = serverContexts.game.CreateEntity();
                server.isMob = true;
                server.AddMobSpeciesId(goblin.Id);
                server.AddNetworkId(TARGET_ID);
                server.AddCapsuleShape(goblin.Radius, goblin.Height);
                server.AddRotation(rotation);
                server.AddBodyHitbox(goblin.Hitbox);
                server.isSwimming = isSwimming;
                server.AddCombatActionState(new CombatActionState
                {
                    ActionId = hasAction ? (ushort)CombatActionId.CreatureAttack : (ushort)CombatActionId.None
                });
                new ResolveMobHitboxesSystem(serverContexts, settings, _catalog, characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>()).Execute();

                tracker.Track(server);
                ReplicationWriter packet = new ReplicationWriter();
                tracker.WriteEverything(packet);
                GameEntity mirror = _game.CreateEntity();
                mirror.isClientMirror = true;
                mirror.AddNetworkId(TARGET_ID);
                mirror.AddCapsuleShape(goblin.Radius, goblin.Height);
                mirror.AddRotation(rotation);
                _replicatedChangeApplier.Apply(packet.WrittenBytes, mirror, _replicatedComponentCatalog, _replicatedChangeApplier.NothingSkipped);
                Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(server.bodyHitbox.Value));

                float3 localPoint = atLyingTorso ? new float3(0f, 1.1f, -0.47f) : new float3(0f, 0.63f, 0f);
                CombatHitShape attack = Sphere(math.mul(rotation, localPoint));
                List<CombatHitShape> serverBody = new List<CombatHitShape>();
                server.bodyHitbox.Value.AddZonesTo(serverBody, float3.zero, rotation, WHOLE_BODY, FULL_DAMAGE);
                bool serverHit = _combatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, serverBody), out _);

                Assert.That(serverHit, Is.EqualTo(expectedHit), "Hit changes between lying and standing torso");
                Assert.That(PredictGeometry(attack, new TargetView(goblin.Radius, goblin.Height)), Is.EqualTo(serverHit),
                    "Cosmetics read the server shape, including upright shooting pose");
            }
            finally
            {
                tracker.Stop();
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void KatanaAboveBat_DoesNotShowAFalseHitOnTheMovementCapsule()
        {
            MobSpeciesDefinition bat = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(BAT_PATH);
            CombatActionDefinition firstStrike = null;

            foreach (CombatActionDefinition action in _catalog.Definitions.Actions)
            {
                if (action.name == "KatanaStrike1")
                    firstStrike = action;
            }

            Assert.That(firstStrike, Is.Not.Null);
            CombatHitShapeDefinition volume = ((StrikeVolumeCombatTargetingData)firstStrike.Instructions[0].Targeting).Volume;
            CombatHitShape attack = volume.ToWorld(float3.zero, 0f);
            float3 feet = new float3(0f, -0.7f, 1f);
            GameEntity target = _game.CreateEntity();
            target.AddNetworkId(TARGET_ID);
            target.AddCapsuleShape(bat.Radius, bat.Height);
            target.AddRotation(quaternion.identity);
            target.AddBodyHitbox(bat.Hitbox);
            List<CombatHitShape> serverBody = new List<CombatHitShape>();
            bat.Hitbox.AddZonesTo(serverBody, feet, quaternion.identity, WHOLE_BODY, FULL_DAMAGE);

            Assert.That(_combatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, serverBody), out _), Is.False,
                "Actual first katana strike passes above the bat body shape");
            Assert.That(PredictGeometry(attack, new TargetView(bat.Radius, bat.Height, feet)), Is.False,
                "Extra movement capsule height must not trigger a number or flash");
        }

        private KatanaHitPredictor CreatePredictor(CombatTargetingModules modules)
        {
            return new KatanaHitPredictor(null, _game, null, null, _catalog, new EmptyWorld(), modules, actionStepTimingDependency: _testComposition.Get<ActionStepTiming>(), actionTriggerClockDependency: _testComposition.Get<ActionTriggerClock>(), combatAimOriginDependency: _testComposition.Get<CombatAimOrigin>(), combatHitQueryDependency: _combatHitQuery, combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(), combatPoseGeometryDependency: _testComposition.Get<CombatPoseGeometry>(), combatPoseReaderDependency: _testComposition.Get<CombatPoseReader>(), livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(), parryWindowRulesDependency: _testComposition.Get<ParryWindowRules>(), playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>(), playerInteractionDependency: _testComposition.Get<PlayerInteraction>(), predictedHitDamageDependency: _testComposition.Get<PredictedHitDamage>());
        }

        private bool TryPredictCutAt(
            KatanaHitPredictor predictor,
            ActionInstructionData instruction,
            uint tick,
            out CombatHitShapeDefinition volume
        )
        {
            CombatActionDefinition action = _combatActionDefinitionCreator.Create(TEST_ACTION_ID, instruction)
                .WithWindupTicks(WINDUP_TICKS)
                .WithActiveTicks(ACTIVE_TICKS);

            try
            {
                MethodInfo findCut = typeof(KatanaHitPredictor).GetMethod("TryGetCutAt", PRIVATE_INSTANCE);
                object[] arguments = { action, instruction, ACTION_START, tick, null };
                bool isCut = (bool)findCut.Invoke(predictor, arguments);
                volume = (CombatHitShapeDefinition)arguments[4];

                return isCut;
            }
            finally
            {
                Object.DestroyImmediate(action);
            }
        }

        private ActionInstructionData CutInstruction(CombatTargetingData targeting)
        {
            return new ActionInstructionData(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, CUT_DELAY), targeting);
        }

        private CombatHitShapeDefinition CutVolume()
        {
            return new CombatHitShapeDefinition(CombatHitShapeType.Sphere, Vector3.zero, 1f, 0f, 0f, WHOLE_BODY, FULL_DAMAGE);
        }

        private bool PredictGeometry(CombatHitShape attack, ICombatantView target)
        {
            Type contextType = typeof(KatanaHitPredictor).GetNestedType("StrikeContext", BindingFlags.NonPublic);
            CharacterView owner = new CharacterView(null, new PlayerPresentationReader(null, _catalog, characterCapabilityRulesDependency: _testComposition.Get<CharacterCapabilityRules>(), combatActionStateMachineDependency: _testComposition.Get<CombatActionStateMachine>(), combatModeRulesDependency: _testComposition.Get<CombatModeRules>(), playerEntityStateCopierDependency: _testComposition.Get<PlayerEntityStateCopier>()), null, null, null, null, _catalog, null, null, actionMotionFinderDependency: _testComposition.Get<ActionMotionFinder>(), actionPoseTimingDependency: _testComposition.Get<ActionPoseTiming>(), bodyZoneMeshesDependency: _testComposition.Get<BodyZoneMeshes>(), bonePlacementDependency: _testComposition.Get<BonePlacement>(), bowAimDependency: _testComposition.Get<BowAim>(), bowMotionDependency: _testComposition.Get<BowMotion>(), characterRigConstantsDependency: _testComposition.Get<CharacterRigConstants>(), climbHoldFinderDependency: _testComposition.Get<ClimbHoldFinder>(), climbHoldSeparatorDependency: _testComposition.Get<ClimbHoldSeparator>(), climbLimbCycleDependency: _testComposition.Get<ClimbLimbCycle>(), climbPoseBonesDependency: _testComposition.Get<ClimbPoseBones>(), climbPoseProgressDependency: _testComposition.Get<ClimbPoseProgress>(), climbTrackPhaseReaderDependency: _testComposition.Get<ClimbTrackPhaseReader>(), climbTransitionDependency: _testComposition.Get<ClimbTransition>(), combatantHeadTopDependency: _testComposition.Get<CombatantHeadTop>(), combatantTorsoBoneDependency: _testComposition.Get<CombatantTorsoBone>(), footMotionMathDependency: _testComposition.Get<FootMotionMath>(), footReachDependency: _testComposition.Get<FootReach>(), gripReachFactoryDependency: _testComposition.Get<GripReachFactory>(), handBonePickerDependency: _testComposition.Get<HandBonePicker>(), humanoidLayerOrderFactoryDependency: _testComposition.Get<HumanoidLayerOrderFactory>(), humanoidLayerOrderValidatorDependency: _testComposition.Get<HumanoidLayerOrderValidator>(), lookDirectionDependency: _testComposition.Get<LookDirection>(), movementStepDependency: _testComposition.Get<MovementStep>(), overhangClearanceDependency: _testComposition.Get<OverhangClearance>(), partTurnDependency: _testComposition.Get<PartTurn>(), projectileLaunchPointDependency: _testComposition.Get<ProjectileLaunchPoint>(), torsoTurnDependency: _testComposition.Get<TorsoTurn>(), visibleActionDefinitionFinderDependency: _testComposition.Get<VisibleActionDefinitionFinder>(), wallFinderDependency: _testComposition.Get<WallFinder>(), wallGripDependency: _testComposition.Get<WallGrip>(), armReachLimiterDependency: _testComposition.Get<ArmReachLimiter>(), climbHoldBlenderDependency: _testComposition.Get<ClimbHoldBlender>(), dodgePoseDependency: _testComposition.Get<DodgePose>(), footCadenceDependency: _testComposition.Get<FootCadence>(), footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(), footLegIndicesDependency: _testComposition.Get<FootLegIndices>(), footMotionDependency: _testComposition.Get<FootMotion>(), footPairTargetsDependency: _testComposition.Get<FootPairTargets>(), footReachLimitDependency: _testComposition.Get<FootReachLimit>(), footStepperDependency: _testComposition.Get<FootStepper>(), footTurnRulesDependency: _testComposition.Get<FootTurnRules>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(), stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(), posePartGeometryFactoryDependency: _testComposition.Get<PosePartGeometryFactory>(), wallLimbReachDependency: _testComposition.Get<WallLimbReach>());
            object context = Activator.CreateInstance(contextType, new object[]
            {
                owner, null, default(PlayerSimulationState), null, 0, attack, 100u
            });
            MethodInfo tryHit = typeof(KatanaHitPredictor).GetMethod("TryHit", PRIVATE_INSTANCE);
            object[] arguments = { context, target, default(CombatHitResult) };

            return (bool)tryHit.Invoke(_predictor, arguments);
        }

        private CombatHitShape Sphere(float3 center)
        {
            const float RADIUS = 0.01f;

            return new CombatHitShape(CombatHitShapeType.Sphere, center, 0f, RADIUS, 0f, 0f, WHOLE_BODY, FULL_DAMAGE);
        }

        private sealed class TestStrikeTargeting : CombatTargetingData
        {
            public readonly CombatHitShapeDefinition Volume;

            public TestStrikeTargeting(CombatHitShapeDefinition volume)
            {
                Volume = volume;
            }
        }

        private sealed class TestStrikeTargetingModule : CombatTargetingModule<TestStrikeTargeting>
        {
            private readonly bool _hasStrikeVolume;

            public TestStrikeTargetingModule(bool hasStrikeVolume)
            {
                _hasStrikeVolume = hasStrikeVolume;
            }

            public override byte HashTag => 1;

            protected override void Validate(TestStrikeTargeting targeting, string owner, List<string> errors) { }
            protected override void WriteFields(CombatContentHashWriter writer, TestStrikeTargeting targeting) { }

            protected override void Resolve(TestStrikeTargeting targeting, in ActionFiring firing, CombatTargetingContext context, List<GameEntity> candidates, ref AbilityTargetBuffer targets)
            {
                throw new InvalidOperationException("A predicted cut only reads the module volume.");
            }

            protected override bool TryGetStrikeVolume(TestStrikeTargeting targeting, out CombatHitShapeDefinition volume)
            {
                volume = targeting.Volume;

                return _hasStrikeVolume;
            }
        }

        private sealed class TargetView : ICombatantView
        {
            public TargetView(float radius, float height, float3 feet = default)
            {
                Shape = new MovementBody { Radius = radius, Height = height };
                FeetPosition = feet;
            }

            public Transform HeadBone => null;
            public Transform TorsoBone => null;
            public CombatantRenderParts RenderParts { get; } = new CombatantRenderParts();

            public bool ExistsInScene => true;
            public uint NetworkId => TARGET_ID;
            public bool IsOwner => false;

            public float3 FeetPosition { get; }
            public float3 VisibleFeetPosition => FeetPosition;
            public Transform VisibleBody => null;
            public Vector3 VisibleHeadTop => Vector3.zero;
            public Vector3 VisibleLaunchPoint => Vector3.zero;

            public MovementBody Shape { get; }

            public void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes) { }

            public void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings) { }

            public bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition)
            {
                action = default(VisibleCombatAction);
                definition = null;

                return false;
            }

            public bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation)
            {
                position = Vector3.zero;
                rotation = Quaternion.identity;

                return false;
            }
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition) => BlockType.Air;
            public bool IsSolid(int3 worldPosition) => false;
            public bool IsResident(int3 chunkCoordinate) => true;
        }
    }
}
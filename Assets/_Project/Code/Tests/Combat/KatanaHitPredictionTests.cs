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

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateBaseline());
            _game = new Contexts().game;
            _predictor = CreatePredictor(CombatTargetingModules.Default);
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
            CombatTargetingModules modules = new CombatTargetingModules(new TestStrikeTargetingModule(hasStrikeVolume));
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

        // Крыло мыши не попадается (коробки только торса и головы), и предсказание обязано промахнуться так же.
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
            bool serverHit = CombatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, serverBody), out _);

            Assert.That(serverHit, Is.EqualTo(expectedHit), "контроль серверной формы из ассета");
            Assert.That(PredictGeometry(attack, new TargetView(species.Radius, species.Height)), Is.EqualTo(serverHit),
                "косметика катаны не должна заменять BodyHitbox капсулой движения");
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
            target.AddBodyHitbox(BodyHitbox.Standing(0.4f, 1.9f));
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
            new RecordCombatHistorySystem(serverContexts, history, _catalog).Execute();
            Assert.That(history.TryGetPose(TICK, TARGET_ID, out CombatHistoryPose past), Is.True);

            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(ReplicatedComponentCatalog.Game);

            try
            {
                tracker.Track(server);
                ReplicationWriter packet = new ReplicationWriter();
                tracker.WriteEverything(packet);
                GameEntity mirror = _game.CreateEntity();
                mirror.AddNetworkId(TARGET_ID);
                // Курс зеркала приходит от сетевого Transform, отдельно от репликации формы.
                mirror.AddRotation(rotation);
                ReplicatedChangeApplier.Apply(packet.Written, mirror, ReplicatedComponentCatalog.Game, ReplicatedChangeApplier.NothingSkipped);
                Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(past.Hitbox));
                List<CombatHitShape> recordedZones = new List<CombatHitShape>();
                past.Hitbox.AddZonesTo(recordedZones, past.Position, past.Rotation, WHOLE_BODY, FULL_DAMAGE);
                TargetView view = new TargetView(RADIUS, HEIGHT, feet);
                float3[] localPoints = { past.Hitbox.Torso.Center, past.Hitbox.Head.Center, movement.PlayerHitbox.Head.Center };

                for (int index = 0; index < localPoints.Length; index++)
                {
                    CombatHitShape attack = Sphere(feet + math.mul(rotation, localPoints[index]));
                    bool serverHit = CombatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, recordedZones), out _);
                    bool expectedHit = index < 2;

                    Assert.That(serverHit, Is.EqualTo(expectedHit), "лежачие торс/голова попадают, стоячая голова — нет");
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
            ReplicatedEntityTracker tracker = new ReplicatedEntityTracker(ReplicatedComponentCatalog.Game);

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
                new ResolveMobHitboxesSystem(serverContexts, settings, _catalog).Execute();

                tracker.Track(server);
                ReplicationWriter packet = new ReplicationWriter();
                tracker.WriteEverything(packet);
                GameEntity mirror = _game.CreateEntity();
                mirror.isClientMirror = true;
                mirror.AddNetworkId(TARGET_ID);
                mirror.AddCapsuleShape(goblin.Radius, goblin.Height);
                mirror.AddRotation(rotation);
                ReplicatedChangeApplier.Apply(packet.Written, mirror, ReplicatedComponentCatalog.Game, ReplicatedChangeApplier.NothingSkipped);
                Assert.That(mirror.bodyHitbox.Value, Is.EqualTo(server.bodyHitbox.Value));

                float3 localPoint = atLyingTorso ? new float3(0f, 1.1f, -0.47f) : new float3(0f, 0.63f, 0f);
                CombatHitShape attack = Sphere(math.mul(rotation, localPoint));
                List<CombatHitShape> serverBody = new List<CombatHitShape>();
                server.bodyHitbox.Value.AddZonesTo(serverBody, float3.zero, rotation, WHOLE_BODY, FULL_DAMAGE);
                bool serverHit = CombatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, serverBody), out _);

                Assert.That(serverHit, Is.EqualTo(expectedHit), "попадание меняется между лежащим и стоящим торсом");
                Assert.That(PredictGeometry(attack, new TargetView(goblin.Radius, goblin.Height)), Is.EqualTo(serverHit),
                    "косметика читает именно переданную сервером форму, включая выпрямление для стрельбы");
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

            Assert.That(CombatHitQuery.TryHit(attack, new HitboxPose(TARGET_ID, serverBody), out _), Is.False,
                "настоящий первый рез катаны проходит над формой тела мыши");
            Assert.That(PredictGeometry(attack, new TargetView(bat.Radius, bat.Height, feet)), Is.False,
                "цифра и вспышка не должны появляться от лишней высоты капсулы движения");
        }

        private KatanaHitPredictor CreatePredictor(CombatTargetingModules modules)
        {
            return new KatanaHitPredictor(null, _game, null, null, _catalog, new EmptyWorld(), modules);
        }

        private bool TryPredictCutAt(
            KatanaHitPredictor predictor,
            ActionInstructionData instruction,
            uint tick,
            out CombatHitShapeDefinition volume
        )
        {
            CombatActionDefinition action = CombatActionDefinition.Create(TEST_ACTION_ID, instruction)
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

        private static ActionInstructionData CutInstruction(CombatTargetingData targeting)
        {
            return new ActionInstructionData(new PhaseDelayActionTriggerData(ActionTriggerPhase.Active, CUT_DELAY), targeting);
        }

        private static CombatHitShapeDefinition CutVolume()
        {
            return new CombatHitShapeDefinition(CombatHitShapeType.Sphere, Vector3.zero, 1f, 0f, 0f, WHOLE_BODY, FULL_DAMAGE);
        }

        // Вход Predict зависит от сцены и владельца FishNet. Здесь вызывается его реальная проверка
        // геометрии: тесту не нужен сетевой сеанс, но отдельной копии формулы попадания у него нет.
        private bool PredictGeometry(CombatHitShape attack, ICombatantView target)
        {
            Type contextType = typeof(KatanaHitPredictor).GetNestedType("StrikeContext", BindingFlags.NonPublic);
            CharacterView owner = new CharacterView(null, null, null, null, null, _catalog, null, null);
            object context = Activator.CreateInstance(contextType, new object[]
            {
                owner, null, default(PlayerSimulationState), null, 0, attack, 100u
            });
            MethodInfo tryHit = typeof(KatanaHitPredictor).GetMethod("TryHit", PRIVATE_INSTANCE);
            object[] arguments = { context, target, default(CombatHitResult) };

            return (bool)tryHit.Invoke(_predictor, arguments);
        }

        private static CombatHitShape Sphere(float3 center)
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
            public Transform HeadBone => null;
            public Transform TorsoBone => null;
            public TargetView(float radius, float height, float3 feet = default)
            {
                Shape = new MovementBody { Radius = radius, Height = height };
                FeetPosition = feet;
            }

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

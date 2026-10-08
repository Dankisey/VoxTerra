using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.CombatAction.Systems;
using _Project.Code.Shared.Net.Replication;
using _Project.Code.Shared.World;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Project.Code.Tests.Combat
{
    /// <summary>Клиентская цифра попадания проверяет ту же форму тела, по которой сервер списывает здоровье.</summary>
    [TestFixture]
    public sealed class KatanaHitPredictionTests
    {
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const uint TARGET_ID = 5u;
        private const byte WHOLE_BODY = 0;
        private const float FULL_DAMAGE = 1f;
        private const BindingFlags PRIVATE_INSTANCE = BindingFlags.NonPublic | BindingFlags.Instance;

        private CombatCatalog _catalog;
        private GameContext _game;
        private KatanaHitPredictor _predictor;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _catalog.ApplyDefinitionsForAuthoring(CombatCatalogDefaults.CreateM5Baseline());
            _game = new Contexts().game;
            _predictor = new KatanaHitPredictor(null, _game, null, null, _catalog, new EmptyWorld());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        // Крыло мыши больше не попадается (коробки только торса и головы, отзыв 2026-10-07), и предсказание обязано промахнуться так же.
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
                new ResolveMobHitboxesSystem(serverContexts, settings).Execute();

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

        private sealed class TargetView : ICombatantView
        {
            public Transform HeadBone => null;
            public Transform TorsoBone => null;
            public TargetView(float radius, float height, float3 feet = default)
            {
                Shape = new MovementBody { Radius = radius, Height = height };
                FeetPosition = feet;
            }

            public bool IsAlive => true;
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
        }

        private sealed class EmptyWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition) => BlockType.Air;
            public bool IsSolid(int3 worldPosition) => false;
            public bool IsResident(int3 chunkCoordinate) => true;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Shared.World;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEditor;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileWallStopTests
    {
        private const uint SOURCE_ID = 30u;
        private const uint KEY = 75u;
        private const uint BODY_ID = 40u;
        private const ushort DEFINITION_ID = 2;
        private const uint REST_UNTIL_TICK = 700u;
        private const float SPEED = 60f;
        private const float WALL_FRONT = 1f;
        private const float BODY_BEFORE_WALL = 0.75f;
        private const float BODY_BEHIND_WALL = 1.25f;
        private const float LIFETIME_SECONDS = 3f;
        private const float BODY_WAIT_SECONDS = 10f;
        private const float EMBED_DEPTH = 0.1f;
        private const float TOLERANCE = 0.0001f;
        private const int FRAMES_TO_REACH_WALL = 2;
        private const int LATER_TICKS = 12;

        private readonly Vector3 _origin = new Vector3(0.5f, 1.5f, 0.5f);
        private readonly WallWorld _world = new WallWorld();
        private Mesh _mesh;
        private ProjectileDefinition _definition;
        private CombatCatalog _combatCatalog;
        private CombatVisualCatalog _visualCatalog;
        private readonly ProjectileDefinition.ProjectileDefinitionCreator _projectileDefinitionCreator;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ProjectileWallStopTests()
        {
            _projectileDefinitionCreator = _testComposition.Get<ProjectileDefinition.ProjectileDefinitionCreator>();
        }

        [SetUp]
        public void SetUp()
        {
            _mesh = new Mesh { vertices = new[] { Vector3.zero, Vector3.up } };
            _mesh.RecalculateBounds();
            _definition = _projectileDefinitionCreator.Create(DEFINITION_ID, SPEED, 0f, 0.05f);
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

            Object.DestroyImmediate(_mesh);
            Object.DestroyImmediate(_definition);
            Object.DestroyImmediate(_combatCatalog);
            Object.DestroyImmediate(_visualCatalog);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        public void ALocalWallContactFreezesTheFlightUntilServerConfirmationAtDifferentFrameRates(int framesPerTick)
        {
            ProjectileView flying = CreateFlying();
            Transform visual = VisualTransform();
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL, framesPerTick);
            AssertPosition(TipOf(visual), WallContact());
            Vector3 stoppedPosition = visual.position;

            AdvanceTicks(flying, LATER_TICKS, framesPerTick);

            AssertPosition(visual.position, stoppedPosition);
            Assert.That(flying.IsResting, Is.False, "a cosmetic contact cannot author a server rest");
            Assert.That(flying.IsWaitingAtBody, Is.False, "a wall must not use the body timeout");
            Assert.That(flying.IsFinishedAt(0u), Is.False);
        }

        [Test]
        public void AStoppedFlightTakesTheLateServerRestOnTheSameObject()
        {
            ProjectileView flying = CreateFlying().WithRestEmbedDepth(EMBED_DEPTH);
            Transform visual = VisualTransform();
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);
            Vector3 contact = new Vector3(0.55f, 1.45f, WALL_FRONT);

            flying.ApplyRest(RestAt(KEY, contact), null, null);
            flying.Advance(LIFETIME_SECONDS, _world, REST_UNTIL_TICK - 1u);

            Assert.That(VisualTransform(), Is.SameAs(visual));
            Assert.That(VisualCount(), Is.EqualTo(1));
            Assert.That(flying.IsResting, Is.True);
            AssertPosition(visual.position + visual.up * _mesh.bounds.max.y, contact + Vector3.forward * EMBED_DEPTH);
            Assert.That(flying.IsFinishedAt(REST_UNTIL_TICK - 1u), Is.False);
            Assert.That(flying.IsFinishedAt(REST_UNTIL_TICK), Is.True);
        }

        [Test]
        public void AServerSpawnBeyondTheLocalWallResumesTheSameFlight()
        {
            ProjectileView flying = CreateFlying();
            Transform visual = VisualTransform();
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);
            Vector3 serverPosition = new Vector3(_origin.x, _origin.y, 2.5f);

            flying.Apply(SpawnAt(KEY, serverPosition));
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);

            Assert.That(VisualTransform(), Is.SameAs(visual));
            Assert.That(visual.position.z, Is.GreaterThan(serverPosition.z + 1f));
            Assert.That(flying.IsResting, Is.False);
            Assert.That(flying.IsWaitingAtBody, Is.False);
        }

        [Test]
        public void AVisibleBodyBeforeTheWallStillStopsTheFlightFirst()
        {
            PlaneBody body = new PlaneBody(BODY_BEFORE_WALL);
            ProjectileView flying = CreateFlying().WithBodyStop(body, BODY_WAIT_SECONDS);

            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);

            Assert.That(flying.IsWaitingAtBody, Is.True);
            Assert.That(flying.IsResting, Is.False);
            Assert.That(VisualTransform().position.z, Is.EqualTo(BODY_BEFORE_WALL).Within(TOLERANCE));
        }

        [Test]
        public void AVisibleBodyBehindTheWallCannotStealTheWallContact()
        {
            PlaneBody body = new PlaneBody(BODY_BEHIND_WALL);
            ProjectileView flying = CreateFlying().WithBodyStop(body, BODY_WAIT_SECONDS);

            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);

            AssertPosition(TipOf(VisualTransform()), WallContact());
            Assert.That(flying.IsWaitingAtBody, Is.False);
            Assert.That(body.FarthestEnd, Is.LessThanOrEqualTo(WALL_FRONT + TOLERANCE));
        }

        [Test]
        public void AFlightBornInsideABlockDoesNotEscapeThroughItsFarSide()
        {
            Vector3 inside = new Vector3(_origin.x, _origin.y, BODY_BEHIND_WALL);
            ProjectileView flying = new ProjectileView(SpawnAt(KEY, inside), _definition, _mesh, null,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );

            AdvanceTicks(flying, LATER_TICKS);

            AssertPosition(TipOf(VisualTransform()), inside);
            Assert.That(flying.IsResting, Is.False);
        }

        [Test]
        public void AWallContactClearsTheVisibleLaunchOffsetInsteadOfDriftingWhileWaiting()
        {
            ProjectileView flying = CreateFlying();
            flying.StartFrom(_origin + Vector3.right * 2f, LIFETIME_SECONDS);
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);
            Vector3 stoppedPosition = VisualTransform().position;
            Vector3 stoppedTip = TipOf(VisualTransform());

            AdvanceTicks(flying, LATER_TICKS);

            AssertPosition(stoppedTip, WallContact());
            AssertPosition(VisualTransform().position, stoppedPosition);
            Assert.That(flying.IsResting, Is.False);
        }

        [Test]
        public void AStoppedFlightStillExpiresByItsFlightSafetyLifetimeWithoutAServerAnswer()
        {
            ProjectileView flying = new ProjectileView(SpawnAt(KEY, _origin, SimulationTime.TICK_DELTA * 3f), _definition, _mesh, null,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);
            Assert.That(flying.IsFinishedAt(0u), Is.False);
            AssertPosition(TipOf(VisualTransform()), WallContact());

            AdvanceTicks(flying, LATER_TICKS);

            Assert.That(flying.IsFinishedAt(0u), Is.True);
            Assert.That(flying.IsResting, Is.False);
        }

        [Test]
        public void ALateRestForTheStoppedServiceFlightReusesItsExistingVisual()
        {
            ProjectilePresentationService service = CreatePresentation();
            DeliverTo(service, "OnProjectileSpawned", SpawnAt(KEY, _origin));
            ProjectileView flying = VisualsOf(service)[VisualKey(KEY)];
            AdvanceTicks(flying, FRAMES_TO_REACH_WALL);

            DeliverTo(service, "OnProjectileRested", RestAt(KEY, WallContact()));

            Assert.That(VisualsOf(service).Count, Is.EqualTo(1));
            Assert.That(VisualsOf(service)[VisualKey(KEY)], Is.SameAs(flying));
            Assert.That(flying.IsResting, Is.True);
            Assert.That(VisualCount(), Is.EqualTo(1));
        }

        [Test]
        public void AnOlderRestAndANewWallShotRemainTwoVisualsAfterTheNewRestAndAnOldSpawn()
        {
            const uint NEW_KEY = KEY + 1u;
            ProjectilePresentationService service = CreatePresentation();
            DeliverTo(service, "OnProjectileRested", RestAt(KEY, new Vector3(-2f, 1f, WALL_FRONT)));
            ProjectileView olderRest = VisualsOf(service)[VisualKey(KEY)];
            DeliverTo(service, "OnProjectileSpawned", SpawnAt(NEW_KEY, _origin));
            ProjectileView newShot = VisualsOf(service)[VisualKey(NEW_KEY)];
            AdvanceTicks(newShot, FRAMES_TO_REACH_WALL);

            DeliverTo(service, "OnProjectileRested", RestAt(NEW_KEY, WallContact()));
            DeliverTo(service, "OnProjectileSpawned", SpawnAt(NEW_KEY, _origin));

            Assert.That(VisualsOf(service).Count, Is.EqualTo(2));
            Assert.That(VisualCount(), Is.EqualTo(2));
            Assert.That(VisualsOf(service)[VisualKey(KEY)], Is.SameAs(olderRest));
            Assert.That(VisualsOf(service)[VisualKey(NEW_KEY)], Is.SameAs(newShot));
            Assert.That(olderRest.IsResting, Is.True);
            Assert.That(newShot.IsResting, Is.True);
        }

        [Test]
        public void AnUnknownChunkDoesNotStopTheCosmeticFlightAtTheVisibilityBoundary()
        {
            const int FLIGHT_TICKS = 4;
            UnknownChunkWorld world = new UnknownChunkWorld(false);
            ProjectileVoxelWorld cosmeticWorld = new ProjectileVoxelWorld(world);
            int3 unknownCell = new int3(0, 1, WorldConstants.CHUNK_SIZE);
            Assert.That(world.GetBlock(unknownCell), Is.EqualTo(BlockType.Stone));
            Assert.That(world.IsSolid(unknownCell), Is.True);
            Vector3 origin = new Vector3(_origin.x, _origin.y, WorldConstants.CHUNK_SIZE - 1.5f);
            ProjectileView flying = new ProjectileView(SpawnAt(KEY, origin), _definition, _mesh, null,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );

            AdvanceTicksInWorld(flying, cosmeticWorld, FLIGHT_TICKS);

            Assert.That(VisualTransform().position.z, Is.GreaterThan(WorldConstants.CHUNK_SIZE + 1f));
            Assert.That(flying.IsResting, Is.False);
            Assert.That(flying.IsWaitingAtBody, Is.False);
        }

        [Test]
        public void AKnownWallBeforeAnUnknownChunkStillStopsTheCosmeticFlight()
        {
            const int FLIGHT_TICKS = 4;
            UnknownChunkWorld world = new UnknownChunkWorld(true);
            ProjectileVoxelWorld cosmeticWorld = new ProjectileVoxelWorld(world);
            Vector3 origin = new Vector3(_origin.x, _origin.y, WorldConstants.CHUNK_SIZE - 1.5f);
            Vector3 wallContact = new Vector3(_origin.x, _origin.y, WorldConstants.CHUNK_SIZE - 1f);
            ProjectileView flying = new ProjectileView(SpawnAt(KEY, origin), _definition, _mesh, null,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );

            AdvanceTicksInWorld(flying, cosmeticWorld, FLIGHT_TICKS);
            Vector3 stoppedPosition = VisualTransform().position;
            AssertPosition(TipOf(VisualTransform()), wallContact);
            AdvanceTicksInWorld(flying, cosmeticWorld, LATER_TICKS);

            AssertPosition(VisualTransform().position, stoppedPosition);
            Assert.That(flying.IsResting, Is.False);
            Assert.That(flying.IsWaitingAtBody, Is.False);
        }

        [Test]
        public void TheSolidFloorBelowTheWorldStopsTheTipEvenWithoutAResidentChunk()
        {
            ProjectileVoxelWorld cosmeticWorld = new ProjectileVoxelWorld(new UnloadedWorldWithBounds());
            Vector3 origin = new Vector3(_origin.x, 0.5f, _origin.z);
            ProjectileVisualMessage spawn = new ProjectileVisualMessage(
                SOURCE_ID, KEY, DEFINITION_ID, origin, Vector3.down * SPEED, 0f, LIFETIME_SECONDS
            );
            ProjectileView flying = new ProjectileView(spawn, _definition, _mesh, null, projectileMotionDependency: _testComposition.Get<ProjectileMotion>());

            AdvanceTicksInWorld(flying, cosmeticWorld, LATER_TICKS);

            AssertPosition(TipOf(VisualTransform()), new Vector3(origin.x, 0f, origin.z));
            Assert.That(flying.IsResting, Is.False);
            Assert.That(flying.IsWaitingAtBody, Is.False);
        }

        [Test]
        public void TheAirAboveTheWorldDoesNotStopAFlightWithoutAResidentChunk()
        {
            const int FLIGHT_TICKS = 4;
            ProjectileVoxelWorld cosmeticWorld = new ProjectileVoxelWorld(new UnloadedWorldWithBounds());
            Vector3 origin = new Vector3(_origin.x, WorldConstants.WORLD_HEIGHT_BLOCKS - 0.5f, _origin.z);
            ProjectileVisualMessage spawn = new ProjectileVisualMessage(
                SOURCE_ID, KEY, DEFINITION_ID, origin, Vector3.up * SPEED, 0f, LIFETIME_SECONDS
            );
            ProjectileView flying = new ProjectileView(spawn, _definition, _mesh, null, projectileMotionDependency: _testComposition.Get<ProjectileMotion>());

            AdvanceTicksInWorld(flying, cosmeticWorld, FLIGHT_TICKS);

            Assert.That(VisualTransform().position.y, Is.GreaterThan(WorldConstants.WORLD_HEIGHT_BLOCKS + 1f));
            Assert.That(flying.IsResting, Is.False);
            Assert.That(flying.IsWaitingAtBody, Is.False);
        }

        private ProjectileView CreateFlying()
        {
            return new ProjectileView(SpawnAt(KEY, _origin), _definition, _mesh, null,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );
        }

        private ProjectileVisualMessage SpawnAt(uint key, Vector3 position, float lifetimeSeconds = LIFETIME_SECONDS)
        {
            return new ProjectileVisualMessage(SOURCE_ID, key, DEFINITION_ID, position, Vector3.forward * SPEED, 0f, lifetimeSeconds);
        }

        private ProjectileRestMessage RestAt(uint key, Vector3 contact)
        {
            return new ProjectileRestMessage(SOURCE_ID, key, DEFINITION_ID, contact, Vector3.forward, REST_UNTIL_TICK, 0u, contact, Vector3.forward);
        }

        private Vector3 WallContact()
        {
            return new Vector3(_origin.x, _origin.y, WALL_FRONT);
        }

        private void AdvanceTicks(ProjectileView flying, int ticks, int framesPerTick = 1)
        {
            float deltaTime = SimulationTime.TICK_DELTA / framesPerTick;

            for (int frame = 0; frame < ticks * framesPerTick; frame++)
                flying.Advance(deltaTime, _world, 0u);
        }

        private void AdvanceTicksInWorld(ProjectileView flying, IWorld world, int ticks)
        {
            for (int tick = 0; tick < ticks; tick++)
                flying.Advance(SimulationTime.TICK_DELTA, world, 0u);
        }

        private ProjectilePresentationService CreatePresentation()
        {
            _combatCatalog = ScriptableObject.CreateInstance<CombatCatalog>();
            _combatCatalog.ApplyDefinitionsForAuthoring(new CombatCatalogData(
                Array.Empty<AbilityDefinition>(), Array.Empty<StatusDefinition>(), Array.Empty<StatDefinition>(),
                Array.Empty<DamageTypeDefinition>(), Array.Empty<WeaponDefinition>(), new[] { _definition }, Array.Empty<ZoneDefinition>()
            ));
            _visualCatalog = ScriptableObject.CreateInstance<CombatVisualCatalog>();
            SerializedObject authoring = new SerializedObject(_visualCatalog);
            SerializedProperty projectiles = authoring.FindProperty(CombatVisualCatalog.PROJECTILES_FIELD);
            projectiles.arraySize = 1;
            SerializedProperty visual = projectiles.GetArrayElementAtIndex(0);
            visual.FindPropertyRelative(ProjectileVisual.PROJECTILE_FIELD).objectReferenceValue = _definition;
            visual.FindPropertyRelative(ProjectileVisual.MESH_FIELD).objectReferenceValue = _mesh;
            authoring.ApplyModifiedPropertiesWithoutUndo();

            return new ProjectilePresentationService(null, null, null, _visualCatalog, null, _combatCatalog, _world,
                bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                bodyRestPlacerDependency: _testComposition.Get<BodyRestPlacer>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );
        }

        private void DeliverTo<TMessage>(ProjectilePresentationService service, string handlerName, TMessage message)
        {
            MethodInfo handler = typeof(ProjectilePresentationService).GetMethod(handlerName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(handler, Is.Not.Null);
            handler.Invoke(service, new object[] { message, Channel.Reliable });
        }

        private Dictionary<ulong, ProjectileView> VisualsOf(ProjectilePresentationService service)
        {
            FieldInfo field = typeof(ProjectilePresentationService).GetField(ProjectilePresentationService.VISUALS_FIELD, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);

            return (Dictionary<ulong, ProjectileView>)field.GetValue(service);
        }

        private ulong VisualKey(uint key)
        {
            const int SOURCE_SHIFT = 32;

            return ((ulong)SOURCE_ID << SOURCE_SHIFT) | key;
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
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(TOLERANCE));
        }

        private Vector3 TipOf(Transform visual)
        {
            return visual.position + visual.rotation * Vector3.up * _mesh.bounds.max.y;
        }

        private sealed class WallWorld : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return worldPosition.z == (int)WALL_FRONT;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return true;
            }
        }

        private sealed class UnknownChunkWorld : IWorld
        {
            private readonly bool _hasKnownWall;

            public UnknownChunkWorld(bool hasKnownWall)
            {
                _hasKnownWall = hasKnownWall;
            }

            public BlockType GetBlock(int3 worldPosition)
            {
                return IsSolid(worldPosition) ? BlockType.Stone : BlockType.Air;
            }

            public bool IsSolid(int3 worldPosition)
            {
                bool isUnknown = worldPosition.z >= WorldConstants.CHUNK_SIZE;
                bool isKnownWall = _hasKnownWall && worldPosition.z == WorldConstants.CHUNK_SIZE - 1;

                return isUnknown || isKnownWall;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return chunkCoordinate.z < 1;
            }
        }

        private sealed class UnloadedWorldWithBounds : IWorld
        {
            public BlockType GetBlock(int3 worldPosition)
            {
                return worldPosition.y >= WorldConstants.WORLD_HEIGHT_BLOCKS ? BlockType.Air : BlockType.Stone;
            }

            public bool IsSolid(int3 worldPosition)
            {
                return GetBlock(worldPosition) == BlockType.Stone;
            }

            public bool IsResident(int3 chunkCoordinate)
            {
                return false;
            }
        }

        private sealed class PlaneBody : IProjectileBodyFinder
        {
            private readonly float _front;

            public PlaneBody(float front)
            {
                _front = front;
            }

            public float FarthestEnd { get; private set; }

            public bool TryFindContact(
                float3 start,
                float3 end,
                float radius,
                uint sourceNetworkId,
                uint passedNetworkId,
                uint tick,
                out float3 center,
                out uint bodyNetworkId
            )
            {
                FarthestEnd = math.max(FarthestEnd, end.z);
                center = end;
                bodyNetworkId = 0u;
                bool crossesBody = passedNetworkId != BODY_ID && start.z <= _front && end.z >= _front;

                if (crossesBody == false)
                    return false;

                float fraction = (_front - start.z) / (end.z - start.z);
                center = math.lerp(start, end, fraction);
                bodyNetworkId = BODY_ID;

                return true;
            }
        }
    }
}

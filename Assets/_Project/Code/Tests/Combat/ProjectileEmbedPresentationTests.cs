using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Shared.Net.Messages;
using _Project.Code.Tests.Infrastructure;
using FishNet.Transporting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Combat.Targeting;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileEmbedPresentationTests
    {
        private const string VISUALS_PATH = "Assets/_Project/Settings/Combat/CombatVisualCatalog.asset";
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset";
        private const string GOBLIN_GAMEPLAY_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string MATERIAL_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const string TORSO_PART_NAME = "Torso";
        private const string TUNIC_PART_NAME = "Upper tunic";
        private const float ARROW_HEAD_LENGTH = 3f / 32f;
        private const float EXPECTED_EMBED_DEPTH = 0.38f;
        private const float EPSILON = 0.0001f;
        private const uint SOURCE_ID = 30u;
        private const uint KEY = 75u;
        private const uint SURFACE_ID = 40u;
        private const uint UNTIL_TICK = 700u;

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<Mesh> _meshes = new List<Mesh>();
        private ProjectileVisual _visual;
        private ProjectileDefinition _arrow;
        private CombatVisualCatalog _visuals;
        private CombatCatalog _combat;
        private Material _material;
        private GameObjectFactory _objects;
        private CreatureBody _body;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());

        [SetUp]
        public void SetUp()
        {
            _visuals = AssetDatabase.LoadAssetAtPath<CombatVisualCatalog>(VISUALS_PATH);
            _combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
            _material = AssetDatabase.LoadAssetAtPath<Material>(MATERIAL_PATH);
            Assert.That(_visuals, Is.Not.Null);
            Assert.That(_combat, Is.Not.Null);
            _visual = _visuals.Projectiles[0];
            Assert.That(_visual.Name, Is.EqualTo("Arrow"));
            _arrow = _combat.Definitions.ProjectileById(_visual.ProjectileId);
            Assert.That(_visual.Mesh, Is.Not.Null);
            Assert.That(_arrow, Is.Not.Null);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();

            foreach (Mesh mesh in _meshes)
                Object.DestroyImmediate(mesh);

            _meshes.Clear();
            _body?.Destroy();
            _objects?.Dispose();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void RealArrow_BlockRest_HidesTheWholeHeadAndLeavesPartOfTheShaftOutside(bool wasFlying)
        {
            Vector3 contact = new Vector3(2f, 4f, -6f);
            ProjectilePresentationService service = new ProjectilePresentationService(null, null, null, _visuals, _material, _combat, null,
                bodyHitboxFinderDependency: _testComposition.Get<BodyHitboxFinder>(),
                bodyRestPlacerDependency: _testComposition.Get<BodyRestPlacer>(),
                combatHitQueryDependency: _testComposition.Get<CombatHitQuery>(),
                combatInvulnerabilityDependency: _testComposition.Get<CombatInvulnerability>(),
                livingEntityFinderDependency: _testComposition.Get<LivingEntityFinder>(),
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            );
            ProjectileRestMessage rest = RestAt(contact, Vector3.forward, 0u);

            if (wasFlying)
            {
                ProjectileVisualMessage spawn = SpawnAt(contact, true);
                DeliverTo(service, spawn);
            }

            DeliverTo(service, rest);
            Transform visual = TrackVisual(_visual.Mesh);

            Vector3 tip = TipOf(visual);
            Vector3 headBack = tip - Vector3.forward * ARROW_HEAD_LENGTH;
            float embedDepth = Vector3.Dot(tip - contact, Vector3.forward);
            float tailBehindSurface = Vector3.Dot(contact - visual.position, Vector3.forward);
            TestContext.WriteLine("Real arrow mesh bounds: " + _visual.Mesh.bounds + "; tip embed: " + embedDepth);
            Assert.That(embedDepth, Is.EqualTo(EXPECTED_EMBED_DEPTH).Within(EPSILON));
            Assert.That(headBack.z, Is.GreaterThan(contact.z));
            Assert.That(tailBehindSurface, Is.GreaterThan(ARROW_HEAD_LENGTH));
            Assert.That(rest.Position, Is.EqualTo(contact), "The authoritative contact stays unchanged.");
        }

        [Test]
        public void RealArrow_GoblinRest_HidesTheHeadInsideTheActualTorsoMesh()
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(GOBLIN_PATH);
            MobSpeciesDefinition gameplay = AssetDatabase.LoadAssetAtPath<MobSpeciesDefinition>(GOBLIN_GAMEPLAY_PATH);
            Assert.That(species, Is.Not.Null);
            Assert.That(gameplay, Is.Not.Null);
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _body = new CreatureAssembler(_material, _objects,
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                creatureLayerOrderFactoryDependency: _testComposition.Get<CreatureLayerOrderFactory>(),
                creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(),
                creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(),
                footCadenceDependency: _testComposition.Get<FootCadence>(),
                footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(),
                footLegIndicesDependency: _testComposition.Get<FootLegIndices>(),
                footMotionDependency: _testComposition.Get<FootMotion>(),
                footMotionMathDependency: _testComposition.Get<FootMotionMath>(),
                footPairTargetsDependency: _testComposition.Get<FootPairTargets>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                footReachLimitDependency: _testComposition.Get<FootReachLimit>(),
                footStepperDependency: _testComposition.Get<FootStepper>(),
                footTurnRulesDependency: _testComposition.Get<FootTurnRules>(),
                genericPoseLayerOrderDependency: _testComposition.Get<GenericPoseLayerOrder>(),
                groundWingSupportPoseDependency: _testComposition.Get<GroundWingSupportPose>(),
                humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                wallPawPlacementDependency: _testComposition.Get<WallPawPlacement>(),
                boneBlenderDependency: _testComposition.Get<BoneBlender>(),
                dodgePoseDependency: _dodgePose,
                container: new AuthoringComposition().Container
            ).Assemble(species, Vector3.zero, Quaternion.identity);
            MeshRenderer torso = TorsoOf(_body);
            Bounds bounds = torso.bounds;
            BodyBox torsoBox = gameplay.Hitbox.Torso;
            float backOfTorsoBox = torsoBox.Center.z - torsoBox.Size.z * 0.5f;
            Vector3 contact = new Vector3(0f, bounds.center.y, backOfTorsoBox - _arrow.Radius);
            ProjectileView flying = CreateFlying(contact);
            Transform visual = _created[0].transform;

            flying.ApplyRest(RestAt(contact, Vector3.forward, SURFACE_ID), _body.Root.transform, null);

            Vector3 headBack = TipOf(visual) - Vector3.forward * ARROW_HEAD_LENGTH;
            TestContext.WriteLine("Goblin torso bounds: " + bounds + "; contact: " + contact + "; head back: " + headBack);
            Assert.That(headBack.z, Is.GreaterThanOrEqualTo(bounds.min.z - EPSILON), "The arrow head remains in front of the real torso.");
            Assert.That(bounds.Contains(headBack), Is.True);
        }

        [TestCase(0.1f)]
        [TestCase(0.38f)]
        public void CenteredMesh_EmbedsItsTipByTheConfiguredDepthEvenPastItsPivot(float depth)
        {
            Mesh mesh = new Mesh { vertices = new[] { Vector3.down * 0.2f, Vector3.up * 0.2f } };
            mesh.RecalculateBounds();
            _meshes.Add(mesh);
            Vector3 contact = new Vector3(-2f, 3f, 5f);
            ProjectileVisual configured = new ProjectileVisual(_arrow, "Centered test", mesh).WithRestEmbedDepth(depth);
            ProjectileView flying = new ProjectileView(SpawnAt(contact, true), _arrow, mesh, _material,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            )
                .WithRestEmbedDepth(configured.RestEmbedDepth);
            Transform visual = TrackVisual(mesh);

            flying.ApplyRest(RestAt(contact, Vector3.forward, 0u), null, null);

            Vector3 tip = visual.TransformPoint(new Vector3(0f, mesh.bounds.max.y, 0f));
            Assert.That(Vector3.Dot(tip - contact, Vector3.forward), Is.EqualTo(depth).Within(EPSILON));
        }

        private ProjectileView CreateFlying(Vector3 contact)
        {
            ProjectileView flying = new ProjectileView(SpawnAt(contact, false), _arrow, _visual.Mesh, _material,
                projectileMotionDependency: _testComposition.Get<ProjectileMotion>()
            )
                .WithRestEmbedDepth(_visual.RestEmbedDepth);
            TrackVisual(_visual.Mesh);

            return flying;
        }

        private Transform TrackVisual(Mesh mesh)
        {
            MeshFilter[] filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (MeshFilter filter in filters)
            {
                if (filter.name == ProjectileView.OBJECT_NAME && filter.sharedMesh == mesh && _created.Contains(filter.gameObject) == false)
                {
                    _created.Add(filter.gameObject);

                    return filter.transform;
                }
            }

            Assert.Fail("The projectile visual was not created.");

            return null;
        }

        private ProjectileVisualMessage SpawnAt(Vector3 contact, bool startsAtContact)
        {
            return new ProjectileVisualMessage(SOURCE_ID, KEY, _arrow.Id, contact, Vector3.forward, 0f, 2f, startsAtContact);
        }

        private Vector3 TipOf(Transform visual)
        {
            return visual.TransformPoint(new Vector3(0f, _visual.Mesh.bounds.max.y, 0f));
        }

        private ProjectileRestMessage RestAt(Vector3 contact, Vector3 direction, uint surfaceId)
        {
            return new ProjectileRestMessage(SOURCE_ID, KEY, _arrow.Id, contact, direction, UNTIL_TICK, surfaceId, contact, direction);
        }

        private MeshRenderer TorsoOf(CreatureBody body)
        {
            foreach (MeshRenderer part in body.Renderers)
            {
                bool isTorso = part.name.Contains(TORSO_PART_NAME) || part.name == TUNIC_PART_NAME;

                if (isTorso)
                    return part;
            }

            Assert.Fail("The real goblin has no torso mesh.");

            return null;
        }

        private void DeliverTo(ProjectilePresentationService service, ProjectileVisualMessage spawn)
        {
            service.OnProjectileSpawned(spawn, Channel.Reliable);
        }

        private void DeliverTo(ProjectilePresentationService service, ProjectileRestMessage rest)
        {
            service.OnProjectileRested(rest, Channel.Reliable);
        }
    }
}

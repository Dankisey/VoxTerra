using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Combat.Projectiles;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Client.Presentation.Mobs;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Hitboxes;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class ProjectileBodyRestTests
    {
        private const string WOLF_PATH = "Assets/_Project/Settings/Mobs/Species/Wolf.asset";
        private const string BAT_PATH = "Assets/_Project/Settings/Mobs/Species/Bat.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Mobs/Species/GoblinArcher.asset";
        private const string VISUALS_PATH = "Assets/_Project/Settings/Mobs/MobVisualCatalog.asset";
        private const string MOVEMENT_PATH = "Assets/_Project/Settings/Movement/MovementSettings.asset";
        private const string PLAYER_MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string PLAYER_RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string PLAYER_PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const ushort WOLF_ID = 1;
        private const ushort BAT_ID = 2;
        private const ushort GOBLIN_ID = 3;
        private const float ARROW_LENGTH = 0.8125f;
        private const float ARROW_HEAD_LENGTH = 3f / 32f;
        private const float EPSILON = 0.0001f;
        private const uint SOURCE_ID = 30u;
        private const int KEYS = 200;
        private const float BODY_TURN_DEGREES = 40f;
        private const float CHEST_TWIST_DEGREES = 30f;
        private const float CHEST_LEAN_DEGREES = 15f;
        private const int TRIANGLE_CORNERS = 3;
        private const float PARALLEL_LIMIT = 1e-12f;

        private readonly BodyBox _torso = new BodyBox(new float3(0f, 0.63f, 0f), new float3(0.36f, 0.54f, 0.36f));
        private readonly Vector3 _bodyPosition = new Vector3(3f, 1f, -2f);

        private readonly Vector3 _insideProbe = new Vector3(0.3127f, 0.8191f, 0.4801f).normalized;

        private readonly float3[] _flights =
        {
            new float3(0f, 0f, -1f),
            new float3(0f, 0f, 1f),
            new float3(1f, 0f, 0f),
            new float3(0.6f, -0.3f, 0.74f),
            new float3(-0.2f, -0.95f, 0.2f)
        };

        private GameObjectFactory _objects;
        private CreatureBody _body;
        private GameObject _player;
        private readonly BodyRestPlacer _bodyRestPlacer;
        private readonly CombatantTorsoBone _combatantTorsoBone;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ProjectileBodyRestTests()
        {
            _bodyRestPlacer = _testComposition.Get<BodyRestPlacer>();
            _combatantTorsoBone = _testComposition.Get<CombatantTorsoBone>();
        }

        [TearDown]
        public void TearDown()
        {
            _body?.Destroy();
            _objects?.Dispose();

            if (_player != null)
                Object.DestroyImmediate(_player);
        }

        [Test]
        public void Placement_IsTheSameForTheSameArrow_AndDiffersBetweenArrows()
        {
            BodyRestLook look = new BodyRestLook();
            float3 flight = new float3(0f, 0f, -1f);

            BodyRestPlacement first = _bodyRestPlacer.Place(_torso, flight, SOURCE_ID, 5u, look);
            BodyRestPlacement again = _bodyRestPlacer.Place(_torso, flight, SOURCE_ID, 5u, look);
            BodyRestPlacement other = _bodyRestPlacer.Place(_torso, flight, SOURCE_ID, 6u, look);

            Assert.That(math.distance(first.Tip, again.Tip), Is.LessThan(EPSILON));
            Assert.That(first.RollDegrees, Is.EqualTo(again.RollDegrees));
            Assert.That(math.distance(first.Tip, other.Tip), Is.GreaterThan(0.01f));
        }

        [Test]
        public void Placement_TipIsInsideTheZone_EntryFacesTheShooter_TailStaysOutside()
        {
            BodyRestLook look = new BodyRestLook();

            foreach (float3 incoming in _flights)
            {
                float3 flight = math.normalize(incoming);
                int mainAxis = MainAxisOf(flight);

                for (uint key = 0u; key < KEYS; key++)
                {
                    BodyRestPlacement placement = _bodyRestPlacer.Place(_torso, flight, SOURCE_ID, key, look);
                    string where = "flight " + flight + " key " + key + ": tip " + placement.Tip + " dir " + placement.Direction;

                    Assert.That(IsInsideBox(placement.Tip, _torso, look.TipInset - EPSILON), Is.True, where);
                    Assert.That(IsInsideBox(placement.Tip - placement.Direction * ARROW_HEAD_LENGTH, _torso, 0f), Is.True, "head out " + where);
                    Assert.That(IsInsideBox(placement.Tip - placement.Direction * ARROW_LENGTH, _torso, 0f), Is.False, "tail hidden " + where);
                    Assert.That(math.dot(placement.Direction, flight), Is.GreaterThan(0f), "tail away from shooter " + where);

                    float entrySide = (placement.Entry[mainAxis] - _torso.Center[mainAxis]) * math.sign(flight[mainAxis]);
                    Assert.That(entrySide, Is.LessThanOrEqualTo(EPSILON), "entry on the far side " + where);
                    Assert.That(placement.RollDegrees, Is.InRange(0f, 360f));
                }
            }
        }

        [Test]
        public void BoxPlacement_LeavesTipsOutsideTheWolfModel()
        {
            MobSpeciesDefinition wolf = Load<MobSpeciesDefinition>(WOLF_PATH);
            Transform root = AssembleCreature(WOLF_ID);
            List<MeshFilter> meshes = ZoneMeshesOf(BodyHitbox.TORSO_ZONE);
            BodyRestLook look = new BodyRestLook();
            int outside = 0;

            foreach (float3 incoming in _flights)
            {
                for (uint key = 0u; key < KEYS; key++)
                {
                    BodyRestPlacement placement = _bodyRestPlacer.Place(wolf.Hitbox.Torso, math.normalize(incoming), SOURCE_ID, key, look);

                    if (IsInsideAnyMesh(ToWorld(root, placement.Tip), meshes) == false)
                        outside++;
                }
            }

            Assert.That(outside, Is.GreaterThan(0), "Scenario does not reproduce the issue: box placement already lands inside the model");
        }

        [TestCase(WOLF_PATH, WOLF_ID)]
        [TestCase(BAT_PATH, BAT_ID)]
        [TestCase(GOBLIN_PATH, GOBLIN_ID)]
        public void StuckArrowTip_EndsInsideTheVisibleMesh_NearBoxEdges(string speciesPath, ushort speciesId)
        {
            MobSpeciesDefinition species = Load<MobSpeciesDefinition>(speciesPath);
            Transform root = AssembleCreature(speciesId);

            AssertTipsInsideTheModel(root, species.Hitbox, ZoneMeshesOf);
        }

        [Test]
        public void StuckArrowTip_EndsInsideThePlayerModel_NearBoxEdges()
        {
            MovementSettings movement = Load<MovementSettings>(MOVEMENT_PATH);
            CharacterAssembly player = AssemblePlayer(out CreatureRigView rig);

            AssertTipsInsideTheModel(rig.transform, movement.PlayerHitbox, zone => ZoneMeshesOf(zone, rig, player.Renderers));
        }

        [Test]
        public void StuckArrowTip_StaysInsideTheGoblinTorso_WhenTheChestTurns()
        {
            MobSpeciesDefinition goblin = Load<MobSpeciesDefinition>(GOBLIN_PATH);
            Transform root = AssembleCreature(GOBLIN_ID);
            List<MeshFilter> meshes = ZoneMeshesOf(BodyHitbox.TORSO_ZONE);
            Transform chest = _combatantTorsoBone.Of(_body.Rig);
            BodyRestFitter fitter = new BodyRestFitter();
            BodyRestLook look = new BodyRestLook();
            List<HeldArrow> onParts = new List<HeldArrow>();
            List<HeldArrow> onChest = new List<HeldArrow>();

            foreach (float3 incoming in _flights)
            {
                for (uint key = 0u; key < KEYS; key++)
                {
                    BodyRestPlacement box = _bodyRestPlacer.Place(goblin.Hitbox.Torso, math.normalize(incoming), SOURCE_ID, key, look);
                    BodyRestPlacement fitted = fitter.Fit(box, goblin.Hitbox.Torso, root, meshes, look, out Transform part);
                    Assert.That(part, Is.Not.Null, "Torso model not found, key " + key);

                    Vector3 tip = ToWorld(root, fitted.Tip);
                    onParts.Add(new HeldArrow(part, tip));
                    onChest.Add(new HeldArrow(chest, tip));
                }
            }

            chest.rotation = Quaternion.AngleAxis(CHEST_TWIST_DEGREES, root.up)
                * Quaternion.AngleAxis(CHEST_LEAN_DEGREES, root.right)
                * chest.rotation;
            _body.FitTorso();

            int outsideOnChest = 0;

            for (int index = 0; index < onParts.Count; index++)
            {
                Vector3 tipOnPart = onParts[index].Tip;
                Assert.That(IsInsideAnyMesh(tipOnPart, meshes), Is.True, "Tip left the rotated torso, arrow " + index);

                if (IsInsideAnyMesh(onChest[index].Tip, meshes) == false)
                    outsideOnChest++;
            }

            Assert.That(outsideOnChest, Is.GreaterThan(0), "Scenario does not reproduce the issue: tip already stays inside torso when following chest bone");
        }

        private void AssertTipsInsideTheModel(Transform root, BodyHitbox hitbox, System.Func<byte, List<MeshFilter>> meshesOf)
        {
            BodyRestLook look = DefaultLookAtTheBoxFaces();
            BodyRestFitter fitter = new BodyRestFitter();
            byte[] zones = { BodyHitbox.TORSO_ZONE, BodyHitbox.HEAD_ZONE };

            foreach (byte zone in zones)
            {
                BodyBox box = zone == BodyHitbox.HEAD_ZONE ? hitbox.Head : hitbox.Torso;
                List<MeshFilter> meshes = meshesOf(zone);
                Assert.That(meshes, Is.Not.Empty, "Zone " + zone + " has no visible parts");

                foreach (float3 incoming in _flights)
                {
                    float3 flight = math.normalize(incoming);

                    for (uint key = 0u; key < KEYS; key++)
                    {
                        BodyRestPlacement placement = _bodyRestPlacer.Place(box, flight, SOURCE_ID, key, look);
                        BodyRestPlacement fitted = fitter.Fit(placement, box, root, meshes, look, out Transform part);
                        Vector3 tip = ToWorld(root, fitted.Tip);
                        string where = "zone " + zone + " flight " + flight + " key " + key + ": tip " + fitted.Tip;

                        Assert.That(part, Is.Not.Null, "Model not found, " + where);
                        Assert.That(IsInsideAnyMesh(tip, meshes), Is.True, "Tip is outside the model, " + where);
                        Assert.That(math.dot(fitted.Direction, flight), Is.GreaterThan(0f), "Tail does not face the shooter, " + where);
                    }
                }
            }
        }

        private BodyRestLook DefaultLookAtTheBoxFaces()
        {
            BodyRestLook look = new BodyRestLook();
            JsonUtility.FromJsonOverwrite("{\"_spotShare\":1.0}", look);
            Assert.That(look.SpotShare, Is.EqualTo(1f));

            return look;
        }

        private Transform AssembleCreature(ushort speciesId)
        {
            MobVisualCatalog visuals = Load<MobVisualCatalog>(VISUALS_PATH);
            Assert.That(visuals.TryGetBody(speciesId, out CreatureSpecies species), Is.True);
            Quaternion turn = Quaternion.Euler(0f, BODY_TURN_DEGREES, 0f);
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            _body = new CreatureAssembler(null, _objects, bonePlacementDependency: _testComposition.Get<BonePlacement>(), creatureLayerOrderFactoryDependency: _testComposition.Get<CreatureLayerOrderFactory>(), creatureLegLayoutDependency: _testComposition.Get<CreatureLegLayout>(), creatureWingFinderDependency: _testComposition.Get<CreatureWingFinder>(), footCadenceDependency: _testComposition.Get<FootCadence>(), footGroundQueryDependency: _testComposition.Get<FootGroundQuery>(), footLegIndicesDependency: _testComposition.Get<FootLegIndices>(), footMotionDependency: _testComposition.Get<FootMotion>(), footMotionMathDependency: _testComposition.Get<FootMotionMath>(), footPairTargetsDependency: _testComposition.Get<FootPairTargets>(), footReachDependency: _testComposition.Get<FootReach>(), footReachLimitDependency: _testComposition.Get<FootReachLimit>(), footStepperDependency: _testComposition.Get<FootStepper>(), footTurnRulesDependency: _testComposition.Get<FootTurnRules>(), genericPoseLayerOrderDependency: _testComposition.Get<GenericPoseLayerOrder>(), groundWingSupportPoseDependency: _testComposition.Get<GroundWingSupportPose>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(), movementStepDependency: _testComposition.Get<MovementStep>(), pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(), stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(), wallPawPlacementDependency: _testComposition.Get<WallPawPlacement>(), boneBlenderDependency: _testComposition.Get<BoneBlender>(), dodgePoseDependency: _dodgePose, container: new AuthoringComposition().Container).Assemble(species, _bodyPosition, turn);

            return _body.Root.transform;
        }

        private CharacterAssembly AssemblePlayer(out CreatureRigView rig)
        {
            GameObject model = Load<GameObject>(PLAYER_MODEL_PATH);
            CreatureRigDefinition rigDefinition = Load<CreatureRigDefinition>(PLAYER_RIG_PATH);
            CharacterPartCatalog parts = Load<CharacterPartCatalog>(PLAYER_PARTS_PATH);
            _player = new GameObject("Player body");
            _player.transform.SetPositionAndRotation(_bodyPosition, Quaternion.Euler(0f, BODY_TURN_DEGREES, 0f));
            Object.Instantiate(model, _player.transform, false);
            rig = _testComposition.AddComponent<CreatureRigView>(_player);
            CharacterAssembler assembler = new CharacterAssembler(parts, null, rig: rigDefinition, bonePlacementDependency: _testComposition.Get<BonePlacement>(), damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(), humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>());

            return assembler.Assemble(rig, new AppearanceSet(parts.DefaultPreset));
        }

        private List<MeshFilter> ZoneMeshesOf(byte zone)
        {
            return ZoneMeshesOf(zone, _body.Rig, _body.Renderers);
        }

        private List<MeshFilter> ZoneMeshesOf(byte zone, CreatureRigView rig, IReadOnlyList<MeshRenderer> renderers)
        {
            List<MeshFilter> meshes = new List<MeshFilter>();
            _testComposition.Get<BodyZoneMeshes>().AddTo(zone, rig, renderers, meshes);

            return meshes;
        }

        private Vector3 ToWorld(Transform root, float3 bodyPoint)
        {
            return root.position + root.rotation * (Vector3)bodyPoint;
        }

        private bool IsInsideAnyMesh(Vector3 point, List<MeshFilter> meshes)
        {
            foreach (MeshFilter mesh in meshes)
            {
                if (IsInsideMesh(point, mesh))
                    return true;
            }

            return false;
        }

        private bool IsInsideMesh(Vector3 point, MeshFilter filter)
        {
            Mesh mesh = filter.sharedMesh;
            Matrix4x4 toLocal = filter.transform.worldToLocalMatrix;
            Vector3 origin = toLocal.MultiplyPoint3x4(point);
            Vector3 direction = toLocal.MultiplyVector(_insideProbe);
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            int crossings = 0;

            for (int corner = 0; corner + TRIANGLE_CORNERS <= triangles.Length; corner += TRIANGLE_CORNERS)
            {
                bool isCrossed = IsRayCrossing(origin, direction, vertices[triangles[corner]], vertices[triangles[corner + 1]], vertices[triangles[corner + 2]]);

                if (isCrossed)
                    crossings++;
            }

            return crossings % 2 == 1;
        }

        private bool IsRayCrossing(Vector3 origin, Vector3 direction, Vector3 first, Vector3 second, Vector3 third)
        {
            Vector3 firstEdge = second - first;
            Vector3 secondEdge = third - first;
            Vector3 across = Vector3.Cross(direction, secondEdge);
            float determinant = Vector3.Dot(firstEdge, across);

            if (Mathf.Abs(determinant) < PARALLEL_LIMIT)
                return false;

            Vector3 fromCorner = origin - first;
            float firstWeight = Vector3.Dot(fromCorner, across) / determinant;
            Vector3 side = Vector3.Cross(fromCorner, firstEdge);
            float secondWeight = Vector3.Dot(direction, side) / determinant;
            float distance = Vector3.Dot(secondEdge, side) / determinant;

            return firstWeight >= 0f && secondWeight >= 0f && firstWeight + secondWeight <= 1f && distance > 0f;
        }

        private bool IsInsideBox(float3 point, BodyBox box, float inset)
        {
            float3 limit = box.Size * 0.5f - inset;

            return math.all(math.abs(point - box.Center) <= limit + EPSILON);
        }

        private int MainAxisOf(float3 direction)
        {
            float3 size = math.abs(direction);

            if (size.x >= size.y && size.x >= size.z)
                return 0;

            return size.y >= size.z ? 1 : 2;
        }

        private T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);

            return asset;
        }

        private readonly struct HeldArrow
        {
            private readonly Transform _holder;
            private readonly Vector3 _localTip;

            public HeldArrow(Transform holder, Vector3 tip)
            {
                _holder = holder;
                _localTip = holder.InverseTransformPoint(tip);
            }

            public Vector3 Tip => _holder.TransformPoint(_localTip);
        }
        }
    }
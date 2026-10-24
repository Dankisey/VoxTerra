using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class RenderPartsLifecycleTests
    {
        private const string OUTLINE_PATH = "Assets/_Project/Art/Materials/Outline.mat";
        private const string BODY_PATH = "Assets/_Project/Art/Materials/Character.mat";
        private const float OUTLINE_WIDTH = 0.035f;
        private const float GHOST = 0.75f;

        private Scene _scene;
        private GameObject _root;
        private CombatantRenderParts _parts;
        private BodyStatePainter _painter;
        private CombatantBodyHider _hider;
        private int _changes;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());

        [SetUp]
        public void SetUp()
        {
            _changes = 0;
            _scene = EditorSceneManager.NewPreviewScene();
            _root = new GameObject("Render parts test");
            SceneManager.MoveGameObjectToScene(_root, _scene);
            _parts = new CombatantRenderParts();
            _parts.Changed += OnChanged;
            _painter = new BodyStatePainter(_parts, AssetDatabase.LoadAssetAtPath<Material>(OUTLINE_PATH));
            _hider = new CombatantBodyHider(_parts);
        }

        [TearDown]
        public void TearDown()
        {
            _painter.Destroy();
            _hider.Destroy();
            _parts.Changed -= OnChanged;
            Object.DestroyImmediate(_root);
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void MembershipAndBindingChanges_NotifyOnceWhileVisibilityKeepsTheComposition()
        {
            MeshRenderer head = CreateMesh("Head");
            MeshRenderer weapon = CreateMesh("Weapon");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            _parts.Add(weapon, RenderPartKind.Weapon, CreatureBone.RightHand);
            Assert.That(_changes, Is.EqualTo(2));
            Assert.That(_parts.BodyRenderers, Is.EqualTo(new[] { head }));

            _parts.ChangeBone(weapon, CreatureBone.Hips);
            _parts.ChangeBone(weapon, CreatureBone.Hips);
            weapon.gameObject.SetActive(false);

            Assert.That(_changes, Is.EqualTo(3));
            Assert.That(_parts.Revision, Is.EqualTo(3u));
            Assert.That(_parts.Items[1].Bone, Is.EqualTo(CreatureBone.Hips));
            Assert.That(_parts.Items[1].Kind, Is.EqualTo(RenderPartKind.Weapon));
        }

        [Test]
        public void RemovingAnAlreadyDestroyedPart_ClearsItsEntryAndBodyProjection()
        {
            MeshRenderer head = CreateMesh("Head");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            Object.DestroyImmediate(head.gameObject);

            _parts.Remove(head);
            _parts.Remove(head);

            Assert.That(_parts.Items, Is.Empty);
            Assert.That(_parts.BodyRenderers, Is.Empty);
            Assert.That(_changes, Is.EqualTo(2));
        }

        [Test]
        public void LatePart_ReceivesTheCurrentLookWhileUnregisteredNeighboursAreIgnored()
        {
            MeshRenderer head = CreateMesh("Head");
            MeshRenderer unrelated = CreateMesh("Unrelated visual");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            CombatantBodyLook look = OutlinedLook();
            _painter.Paint(look);
            MeshRenderer hat = CreateMesh("Hat");
            _parts.Add(hat, RenderPartKind.Attachment, CreatureBone.Head);

            _painter.Paint(look);

            Assert.That(GhostOf(head), Is.EqualTo(GHOST));
            Assert.That(GhostOf(hat), Is.EqualTo(GHOST));
            Assert.That(GhostOf(unrelated), Is.EqualTo(0f));
            Assert.That(head.transform.Find("Outline"), Is.Not.Null);
            Assert.That(hat.transform.Find("Outline"), Is.Not.Null);
            Assert.That(unrelated.transform.Find("Outline"), Is.Null);
            Assert.That(_parts.BodyRenderers, Is.EqualTo(new[] { head, hat }));
        }

        [Test]
        public void UnchangedLook_DoesNotCreateMoreOutlinesOrOverwriteAnotherVisualProperty()
        {
            MeshRenderer head = CreateMesh("Head");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            CombatantBodyLook look = OutlinedLook();
            _painter.Paint(look);
            _painter.Paint(look);
            uint revision = _parts.Revision;
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            head.GetPropertyBlock(properties);
            properties.SetFloat("_DamageFlash", 0.5f);
            head.SetPropertyBlock(properties);

            _painter.Paint(look);

            head.GetPropertyBlock(properties);
            Assert.That(properties.GetFloat("_DamageFlash"), Is.EqualTo(0.5f));
            Assert.That(_parts.Revision, Is.EqualTo(revision));
            Assert.That(head.GetComponentsInChildren<MeshRenderer>(true).Length, Is.EqualTo(2));
        }

        [Test]
        public void RemovingAPart_RemovesItsOutlineBeforeThePartItselfIsDestroyed()
        {
            MeshRenderer head = CreateMesh("Head");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            CombatantBodyLook look = OutlinedLook();
            _painter.Paint(look);

            _parts.Remove(head);
            _painter.Paint(look);

            Assert.That(head != null, Is.True);
            Assert.That(head.transform.Find("Outline"), Is.Null);
            Assert.That(_parts.Items, Is.Empty);
        }

        [Test]
        public void AHiddenCombatant_ImmediatelyHidesNewPartsAndNewOutlines()
        {
            _hider.Hide();
            MeshRenderer head = CreateMesh("Head");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            Assert.That(head.forceRenderingOff, Is.True);

            _painter.Paint(OutlinedLook());
            MeshRenderer hull = head.transform.Find("Outline").GetComponent<MeshRenderer>();

            Assert.That(hull.forceRenderingOff, Is.True);
            _hider.Show();
            Assert.That(head.forceRenderingOff, Is.False);
            Assert.That(hull.forceRenderingOff, Is.False);
        }

        [Test]
        public void HideAndShow_IncludeNonMeshAndInactivePartsWithoutChangingTheirOwnSwitches()
        {
            MeshRenderer weapon = CreateMesh("Inactive weapon");
            weapon.gameObject.SetActive(false);
            GameObject trailObject = new GameObject("Authored trail");
            trailObject.transform.SetParent(_root.transform, false);
            LineRenderer trail = trailObject.AddComponent<LineRenderer>();
            trail.enabled = false;
            _parts.Add(weapon, RenderPartKind.Weapon);
            _parts.Add(trail, RenderPartKind.Glider);

            _hider.Hide();

            Assert.That(weapon.forceRenderingOff, Is.True);
            Assert.That(trail.forceRenderingOff, Is.True);
            _hider.Show();
            Assert.That(weapon.forceRenderingOff, Is.False);
            Assert.That(trail.forceRenderingOff, Is.False);
            Assert.That(weapon.gameObject.activeSelf, Is.False);
            Assert.That(trail.enabled, Is.False);
        }

        [Test]
        public void CollectingSurfaces_ExcludesOutlinesAndKeepsEquipmentOutOfBodyZones()
        {
            MeshRenderer head = CreateMesh("Head");
            MeshRenderer weapon = CreateMesh("Weapon");
            MeshRenderer glider = CreateMesh("Glider");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            _parts.Add(weapon, RenderPartKind.Weapon, CreatureBone.RightHand);
            _parts.Add(glider, RenderPartKind.Glider);
            _painter.Paint(OutlinedLook());
            List<MeshRenderer> meshes = new List<MeshRenderer>();

            _parts.CollectMeshesInto(meshes);

            Assert.That(meshes, Is.EqualTo(new[] { head, weapon, glider }));
            Assert.That(_parts.BodyRenderers, Is.EqualTo(new[] { head }));
        }

        [Test]
        public void ClosingConsumers_RemovesTheirOutlinesAndEventSubscriptions()
        {
            MeshRenderer head = CreateMesh("Head");
            _parts.Add(head, RenderPartKind.Body, CreatureBone.Head);
            _painter.Paint(OutlinedLook());
            _hider.Hide();

            _painter.Destroy();
            _painter.Destroy();
            _hider.Destroy();
            _hider.Destroy();
            MeshRenderer addedAfterClose = CreateMesh("After close");
            _parts.Add(addedAfterClose, RenderPartKind.Body, CreatureBone.Head);

            Assert.That(head.transform.Find("Outline"), Is.Null);
            Assert.That(addedAfterClose.forceRenderingOff, Is.False);
        }

        [Test]
        public void FailedCreatureAssembly_RollsBackAlreadyRegisteredParts()
        {
            const string SPECIES_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
            BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", flags, null, new[] { typeof(Scene) }, null);
            MethodInfo getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", flags);
            MethodInfo clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", flags);
            Scene previous = (Scene)getTarget.Invoke(null, null);
            GameObjectFactory objects = new GameObjectFactory(new PreloadedAssetsLoader());
            bool shouldFail = true;
            System.Action failOnce = () =>
            {
                if (shouldFail == false)
                    return;

                shouldFail = false;
                throw new System.InvalidOperationException("Creation interrupted after registration");
            };

            try
            {
                setTarget.Invoke(null, new object[] { _scene });
                _parts.Changed += failOnce;
                CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(SPECIES_PATH);
                Material material = AssetDatabase.LoadAssetAtPath<Material>(BODY_PATH);
                CreatureAssembler assembler = new CreatureAssembler(material, objects,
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
                );

                Assert.Throws<System.InvalidOperationException>(() => assembler.Assemble(species, Vector3.zero, Quaternion.identity, _parts));
                Assert.That(shouldFail, Is.False);
                Assert.That(_parts.Items, Is.Empty);
                Assert.That(_parts.BodyRenderers, Is.Empty);
            }
            finally
            {
                _parts.Changed -= failOnce;
                objects.Dispose();
                bool hasTarget = previous.IsValid() && previous.isLoaded && previous != SceneManager.GetActiveScene();

                if (hasTarget)
                    setTarget.Invoke(null, new object[] { previous });
                else
                    clearTarget.Invoke(null, null);
            }
        }

        private void OnChanged()
        {
            _changes++;
        }

        private MeshRenderer CreateMesh(string name)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(_root.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            MeshRenderer renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(BODY_PATH);

            return renderer;
        }

        private CombatantBodyLook OutlinedLook()
        {
            return new CombatantBodyLook(OUTLINE_WIDTH, Color.white, GHOST);
        }

        private float GhostOf(MeshRenderer renderer)
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);

            return properties.GetFloat("_Ghost");
        }
    }
}

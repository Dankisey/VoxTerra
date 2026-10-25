using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Glide;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Combatants;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class GliderModelTests
    {
        private const string CHARACTER_MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string LEFT_GRIP_PATH = "Frame/LeftGrip";
        private const string RIGHT_GRIP_PATH = "Frame/RightGrip";
        private const float FULL_SIZE = 1f;
        private const float MODEL_SCALE = 0.72f;
        private const float PARENT_SCALE = 2f;
        private const float SETTLE_SECONDS = 1f;
        private const float MODEL_CHANGE_DISTANCE = 0.05f;
        private const float POSITION_TOLERANCE = 0.0001f;

        private readonly Vector3 _frameOffset = new Vector3(0.1f, -0.4f, 0.15f);
        private readonly Quaternion _frameRotation = Quaternion.Euler(10f, 15f, -20f);
        private readonly Vector3 _frameScale = new Vector3(1.2f, 0.8f, 1.1f);
        private readonly Vector3 _firstLeftGrip = new Vector3(-0.25f, -0.3f, 0.15f);
        private readonly Vector3 _firstRightGrip = new Vector3(0.4f, -0.25f, 0.25f);
        private readonly Vector3 _secondLeftGrip = new Vector3(-0.6f, -0.2f, -0.1f);
        private readonly Vector3 _secondRightGrip = new Vector3(0.15f, -0.45f, 0.25f);
        private readonly Vector3 _rootPosition = new Vector3(2f, 3f, 4f);
        private readonly Quaternion _rootRotation = Quaternion.Euler(0f, 35f, 0f);

        private readonly List<Object> _created = new List<Object>();

        private CharacterAnimationSettings _animation;
        private CreatureRigView _rig;
        private CharacterProportions _body;
        private Scene _scene;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly PoseTrackFactory _poseTrackFactory;
        private readonly RigRest _rigRest;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly WallLimbReach _wallLimbReach;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public GliderModelTests()
        {
            _footReach = _testComposition.Get<FootReach>();
            _posePartGeometryFactory = _testComposition.Get<PosePartGeometryFactory>();
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
            _wallLimbReach = _testComposition.Get<WallLimbReach>();
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _poseTrackFactory = _testComposition.Get<PoseTrackFactory>();
            _rigRest = _testComposition.Get<RigRest>();
        }

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.NewPreviewScene();
            _animation = _characterAnimationSettingsFactory.CreateDefault();
            _created.Add(_animation);
            _created.Add(_animation.Legs);
            _created.Add(_animation.Arms);
            _created.Add(_animation.Body);
            _created.Add(_animation.Pose);
        }

        [TearDown]
        public void TearDown()
        {
            for (int index = _created.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(_created[index]);

            _created.Clear();
            EditorSceneManager.ClosePreviewScene(_scene);
        }

        [Test]
        public void NestedGrips_AreMeasuredInModelAxesIncludingTheirParents()
        {
            GliderModel model = CreateModel("Nested grips", _firstLeftGrip, _firstRightGrip);
            Vector3 expectedLeft = PointInModel(_firstLeftGrip);
            Vector3 expectedRight = PointInModel(_firstRightGrip);
            model.transform.SetPositionAndRotation(_rootPosition, Quaternion.Euler(25f, 40f, -15f));
            model.transform.localScale = new Vector3(2f, 0.7f, 1.3f);

            Assert.That(model.HasGrips, Is.True);
            AssertPoint(model.LeftGripPoint, expectedLeft);
            AssertPoint(model.RightGripPoint, expectedRight);
            Assert.That(Vector3.Distance(model.LeftGripPoint, _firstLeftGrip), Is.GreaterThan(MODEL_CHANGE_DISTANCE));
        }

        [TestCase(1f, 1f)]
        [TestCase(0.72f, 1f)]
        [TestCase(1f, 1.3f)]
        public void ReplacingAnAsymmetricModel_MovesTheHandsToItsRenderedGripsWithoutEditingTheTrack(float armatureScale, float viewScale)
        {
            CreateRig(armatureScale, viewScale);
            GliderModel first = CreateModel("First glider", _firstLeftGrip, _firstRightGrip);
            GliderModel second = CreateModel("Second glider", _secondLeftGrip, _secondRightGrip);
            PoseTrack track = CreateGripTrack();
            CharacterGlidePoseSettings settings = _animation.Body.GlidePose;
            settings.WithTrackForAuthoring(track);
            string savedTrack = JsonUtility.ToJson(track);
            CharacterGlidePose pose = new CharacterGlidePose(
                movementStepDependency: _testComposition.Get<MovementStep>(),
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );

            GliderModel firstInstance = PlaceModel(first, pose);
            Vector3 firstLeft = Bone(CreatureBone.LeftHand).position;
            Vector3 firstRight = Bone(CreatureBone.RightHand).position;
            AssertHandsOnGrips(firstInstance);

            GliderModel secondInstance = PlaceModel(second, pose);

            AssertHandsOnGrips(secondInstance);
            Assert.That(Vector3.Distance(Bone(CreatureBone.LeftHand).position, firstLeft), Is.GreaterThan(MODEL_CHANGE_DISTANCE));
            Assert.That(Vector3.Distance(Bone(CreatureBone.RightHand).position, firstRight), Is.GreaterThan(MODEL_CHANGE_DISTANCE));
            Assert.That(settings.Track, Is.SameAs(track));
            Assert.That(JsonUtility.ToJson(track), Is.EqualTo(savedTrack));
            AssertPoint(_rig.transform.position, _rootPosition);
        }

        [Test]
        public void FoldingAndPlacement_KeepTheSharedMeshAndUnfoldToTheSameGripScale()
        {
            GliderModel model = CreateModel("Shared wing mesh", _firstLeftGrip, _firstRightGrip);
            _animation.Body.GlidePose.WithModelForAuthoring(model);
            GameObject parent = CreateRoot("Scaled glider parent");
            parent.transform.SetPositionAndRotation(_rootPosition, _rootRotation);
            parent.transform.localScale = Vector3.one * PARENT_SCALE;
            Mesh sourceMesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            Vector3[] originalVertices = sourceMesh.vertices;
            GliderWing wing = new GliderWingAssembler(_animation).Assemble(parent.transform);
            Assert.IsNotNull(wing);
            GliderModel instance = parent.GetComponentInChildren<GliderModel>(true);
            MeshFilter filter = instance.GetComponentInChildren<MeshFilter>(true);
            Vector3 position = new Vector3(4f, 5f, 6f);
            Quaternion rotation = Quaternion.Euler(20f, 55f, -30f);

            wing.Place(position, rotation, 0f, MODEL_SCALE);

            Assert.That(instance.gameObject.activeSelf, Is.True);
            Assert.That(instance.transform.localScale.x, Is.GreaterThan(0f));
            Assert.That(instance.transform.localScale.x, Is.LessThan(MODEL_SCALE / PARENT_SCALE));
            AssertPoint(instance.transform.position, position);
            Assert.That(filter.sharedMesh, Is.SameAs(sourceMesh));

            wing.Place(position, rotation, FULL_SIZE, MODEL_SCALE);

            AssertPoint(instance.transform.lossyScale, Vector3.one * MODEL_SCALE);
            AssertPoint(instance.transform.Find(LEFT_GRIP_PATH).position, position + rotation * (PointInModel(_firstLeftGrip) * MODEL_SCALE));
            AssertPoint(instance.transform.Find(RIGHT_GRIP_PATH).position, position + rotation * (PointInModel(_firstRightGrip) * MODEL_SCALE));
            Assert.That(filter.sharedMesh, Is.SameAs(sourceMesh));
            Assert.That(sourceMesh.vertices, Is.EqualTo(originalVertices));
            wing.Hide();
            Assert.That(instance.gameObject.activeSelf, Is.False);
        }

        [Test]
        public void AllModelRenderers_AreRegisteredEvenWhenInactive_AndRemovedAfterSceneTeardown()
        {
            GliderModel model = CreateModel("Registered model", _firstLeftGrip, _firstRightGrip);
            model.GetComponentInChildren<MeshFilter>().gameObject.AddComponent<MeshRenderer>();
            Transform child = CreateChild(model.transform, "Hidden authored trail");
            child.gameObject.AddComponent<LineRenderer>();
            child.gameObject.SetActive(false);
            _animation.Body.GlidePose.WithModelForAuthoring(model);
            GameObject parent = CreateRoot("Registered glider parent");
            CombatantRenderParts parts = new CombatantRenderParts();
            GliderWing wing = new GliderWingAssembler(_animation).Assemble(parent.transform, parts);

            Assert.That(parts.Items.Count, Is.EqualTo(2));
            Assert.That(parts.BodyRenderers, Is.Empty);

            foreach (CombatantRenderPart part in parts.Items)
                Assert.That(part.Kind, Is.EqualTo(RenderPartKind.Glider));

            Object.DestroyImmediate(parent);
            wing.Destroy();
            wing.Destroy();
            Assert.That(parts.Items, Is.Empty);
            Assert.That(model != null, Is.True);
        }

        private GliderModel CreateModel(string name, Vector3 leftPoint, Vector3 rightPoint)
        {
            GameObject root = CreateRoot(name);
            GliderModel model = root.AddComponent<GliderModel>();
            Transform frame = CreateChild(root.transform, "Frame");
            frame.localPosition = _frameOffset;
            frame.localRotation = _frameRotation;
            frame.localScale = _frameScale;
            Transform left = CreateChild(frame, "LeftGrip");
            Transform right = CreateChild(frame, "RightGrip");
            left.localPosition = leftPoint;
            right.localPosition = rightPoint;
            SerializedObject source = new SerializedObject(model);
            source.FindProperty(GliderModel.LEFT_GRIP_FIELD).objectReferenceValue = left;
            source.FindProperty(GliderModel.RIGHT_GRIP_FIELD).objectReferenceValue = right;
            source.ApplyModifiedPropertiesWithoutUndo();
            source.Dispose();
            Mesh mesh = new Mesh
            {
                name = "Shared glider test mesh",
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.forward },
                triangles = new[] { 0, 1, 2 }
            };
            _created.Add(mesh);
            CreateChild(frame, "Visual").gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;

            return model;
        }

        private PoseTrack CreateGripTrack()
        {
            PosePartMotion left = new PosePartMotion(PosePart.LeftHand, new PosePartKey(Vector3.zero)).FromAnchor(PoseAnchor.GliderBar);
            PosePartMotion right = new PosePartMotion(PosePart.RightHand, new PosePartKey(Vector3.zero)).FromAnchor(PoseAnchor.GliderBar);
            PoseTrack track = _poseTrackFactory.Create(new PoseTrackPhase("Model grips", left, right).WithCycle());
            _created.Add(track);

            return track;
        }

        private void CreateRig(float armatureScale, float viewScale)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CHARACTER_MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            Assert.IsNotNull(model, CHARACTER_MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            GameObject root = CreateRoot("Glider pose test");
            root.transform.SetPositionAndRotation(_rootPosition, _rootRotation);
            root.transform.localScale = Vector3.one * viewScale;
            GameObject armature = Object.Instantiate(model, root.transform, false);
            armature.transform.localScale *= armatureScale;
            _rig = _testComposition.AddComponent<CreatureRigView>(root);
            _rig.Bind(definition);
            _body = _characterProportionCalculator.Of(_rig, viewScale, _animation);
        }

        private GliderModel PlaceModel(GliderModel model, CharacterGlidePose pose)
        {
            CharacterGlidePoseSettings settings = _animation.Body.GlidePose;
            settings.WithModelForAuthoring(model);
            GlideState glide = new GlideState { IsOpen = true, Pitch = 0.2f, Bank = -0.25f };
            _rigRest.Place(_rig);
            pose.Advance(glide, false, SETTLE_SECONDS, settings);
            pose.PlaceOver(_rig, _body, settings);
            GliderWing wing = new GliderWingAssembler(_animation).Assemble(_rig.transform);
            Assert.IsNotNull(wing);
            GliderModel instance = _rig.transform.GetChild(_rig.transform.childCount - 1).GetComponent<GliderModel>();
            wing.Place(pose.WingPosition, pose.WingRotation, FULL_SIZE, pose.ModelScale);

            return instance;
        }

        private void AssertHandsOnGrips(GliderModel model)
        {
            AssertPoint(Bone(CreatureBone.LeftHand).position, model.transform.Find(LEFT_GRIP_PATH).position);
            AssertPoint(Bone(CreatureBone.RightHand).position, model.transform.Find(RIGHT_GRIP_PATH).position);
        }

        private Transform Bone(CreatureBone bone)
        {
            return _rig.BoneOf(bone);
        }

        private GameObject CreateRoot(string name)
        {
            GameObject root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, _scene);
            _created.Add(root);

            return root;
        }

        private Transform CreateChild(Transform parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);

            return child.transform;
        }

        private Vector3 PointInModel(Vector3 grip)
        {
            return _frameOffset + _frameRotation * Vector3.Scale(_frameScale, grip);
        }

        private void AssertPoint(Vector3 actual, Vector3 expected)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(POSITION_TOLERANCE));
        }
    }
}

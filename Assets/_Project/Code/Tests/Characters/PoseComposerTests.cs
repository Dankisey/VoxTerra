using System.Collections.Generic;
using System.Reflection;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class PoseComposerTests
    {
        private const float POSITION_TOLERANCE = 0.00001f;
        private const float ROTATION_TOLERANCE = 0.001f;
        private const byte RIG_ID = 250;
        private const float ROOT_SCALE = 2f;
        private const float SCALE_TOLERANCE = 0.000001f;

        private readonly BindingFlags _methodFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly MethodInfo _setTarget;
        private readonly MethodInfo _getTarget;
        private readonly MethodInfo _clearTarget;
        private GameObject _root;
        private CreatureRigDefinition _definition;
        private CreatureRigView _rig;
        private PoseComposer _composer;
        private PoseFrame _frame;
        private Scene _preview;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public PoseComposerTests()
        {
            _setTarget = typeof(EditorSceneManager).GetMethod("SetTargetSceneForNewGameObjects", _methodFlags, null, new[] { typeof(Scene) }, null);
            _getTarget = typeof(EditorSceneManager).GetMethod("GetTargetSceneForNewGameObjects", _methodFlags);
            _clearTarget = typeof(EditorSceneManager).GetMethod("ClearTargetSceneForNewGameObjects", _methodFlags);
        }

        [SetUp]
        public void SetUp()
        {
            _preview = EditorSceneManager.NewPreviewScene();
            Scene previousTarget = (Scene)_getTarget.Invoke(null, null);
            Scene activeScene = SceneManager.GetActiveScene();
            _setTarget.Invoke(null, new object[] { _preview });

            try
            {
                AssembleRig();
            }
            finally
            {
                bool hasOtherTarget = previousTarget != activeScene && previousTarget.IsValid() && previousTarget.isLoaded;

                if (hasOtherTarget)
                    _setTarget.Invoke(null, new object[] { previousTarget });
                else
                    _clearTarget.Invoke(null, null);
            }
        }

        private void AssembleRig()
        {
            _root = new GameObject("Pose Composer Test");
            _root.transform.SetPositionAndRotation(new Vector3(3f, 2f, -4f), Quaternion.Euler(8f, 32f, 6f));
            _root.transform.localScale = Vector3.one * ROOT_SCALE;
            Transform hips = AddBone("Hips", _root.transform, new Vector3(0f, 0.4f, 0f));
            Transform chest = AddBone("Chest", hips, new Vector3(0f, 0.5f, 0f));
            Transform head = AddBone("Head", chest, new Vector3(0f, 0.7f, 0f));
            AddBone("Jaw", head, new Vector3(0f, -0.1f, 0.1f));
            AddBone("LeftHand", hips, new Vector3(-0.3f, 0.5f, 0f));
            Transform rightHand = AddBone("RightHand", hips, new Vector3(0.3f, 0.5f, 0f));
            AddBone("WeaponSocket", rightHand, new Vector3(0f, 0f, 0.2f));

            _definition = ScriptableObject.CreateInstance<CreatureRigDefinition>();
            _definition.ApplyForAuthoring(
                RIG_ID,
                "Pose Composer Test",
                CreatureBone.Hips,
                new[]
                {
                    new CreatureRigSlot(CreatureBone.Jaw, "Jaw"),
                    new CreatureRigSlot(CreatureBone.Head, "Head"),
                    new CreatureRigSlot(CreatureBone.Chest, "Chest"),
                    new CreatureRigSlot(CreatureBone.Hips, "Hips"),
                    new CreatureRigSlot(CreatureBone.LeftHand, "LeftHand"),
                    new CreatureRigSlot(CreatureBone.RightHand, "RightHand"),
                    new CreatureRigSlot(CreatureBone.WeaponSocket, "WeaponSocket")
                },
                new CreatureLimb[0]
            );
            _rig = _testComposition.AddComponent<CreatureRigView>(_root);
            _rig.Bind(_definition);
            _composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());
            _frame = new PoseFrame(_rig, null, new PoseClock(7, 0.5f, 0.02f, 3f), movementStepDependency: _testComposition.Get<MovementStep>());
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_definition);
            EditorSceneManager.ClosePreviewScene(_preview);
        }

        [Test]
        public void CreatureFrame_UsesItsRigAndClockWithoutHumanProportions()
        {
            Assert.That(_frame.HasHumanoidPose, Is.False);
            Assert.That(_frame.HumanData.HasValue, Is.False);
            Assert.That(_frame.Clock.Tick, Is.EqualTo(7));
            Assert.That(_frame.Scale, Is.EqualTo(ROOT_SCALE).Within(SCALE_TOLERANCE));
            Assert.That(_frame.ArmatureScale, Is.EqualTo(_rig.ArmatureScale));
        }

        [Test]
        public void ChildBeforeParentInDefinition_IsStillQueriedAfterItsActualParents()
        {
            RecordingLayer layer = new RecordingLayer();
            _composer.Compose(new IPoseLayer[] { layer }, _frame);

            Assert.That(layer.Bones.IndexOf(CreatureBone.Hips), Is.LessThan(layer.Bones.IndexOf(CreatureBone.Chest)));
            Assert.That(layer.Bones.IndexOf(CreatureBone.Chest), Is.LessThan(layer.Bones.IndexOf(CreatureBone.Head)));
            Assert.That(layer.Bones.IndexOf(CreatureBone.Head), Is.LessThan(layer.Bones.IndexOf(CreatureBone.Jaw)));
        }

        [Test]
        public void ParentGoalsAndLocalAdditions_KeepTheChildBoundToItsNewParentWithoutAccumulating()
        {
            Vector3 hipsPosition = new Vector3(0.2f, 0.8f, 0.1f);
            Quaternion hipsTurn = Quaternion.Euler(16f, -24f, 11f);
            Vector3 headPosition = new Vector3(0.1f, 0.6f, -0.05f);
            Quaternion headTurn = Quaternion.Euler(-9f, 13f, 5f);
            Vector3 offset = new Vector3(0.03f, -0.02f, 0.04f);
            Quaternion addition = Quaternion.Euler(7f, 4f, -6f);
            TargetLayer lower = new TargetLayer(
                CreatureBone.Hips,
                new BoneTarget(hipsPosition, true, hipsTurn, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true)
            ).WithTarget(
                CreatureBone.Head,
                new BoneTarget(headPosition, true, headTurn, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true)
            );
            TargetLayer upper = new TargetLayer(CreatureBone.Head, new BoneTarget(offset, true, addition, true, BoneTarget.FULL_WEIGHT, true, true, true));
            IPoseLayer[] layers = { lower, upper };

            _composer.Compose(layers, _frame);

            Transform head = _rig.BoneOf(CreatureBone.Head);
            Vector3 expectedLocal = headPosition + offset;
            Quaternion expectedRotation = headTurn * addition;
            Assert.That(Vector3.Distance(head.localPosition, expectedLocal), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(head.localRotation, expectedRotation), Is.LessThan(ROTATION_TOLERANCE));
            Assert.That(Vector3.Distance(head.position, head.parent.TransformPoint(expectedLocal)), Is.LessThan(POSITION_TOLERANCE));
            Vector3 firstPosition = head.position;
            Quaternion firstRotation = head.rotation;

            _composer.Compose(layers, _frame);

            Assert.That(Vector3.Distance(head.position, firstPosition), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(head.rotation, firstRotation), Is.LessThan(ROTATION_TOLERANCE));
        }

        [Test]
        public void WorldGoal_StaysInTheWorldUnderAPosedParent()
        {
            Vector3 position = new Vector3(-2f, 5f, 3f);
            Quaternion rotation = Quaternion.Euler(21f, 72f, -9f);
            TargetLayer layer = new TargetLayer(
                CreatureBone.Hips,
                new BoneTarget(new Vector3(0f, 0.9f, 0f),
                    true, Quaternion.Euler(30f, 40f, 20f),
                    true,
                    BoneTarget.FULL_WEIGHT,
                    false,
                    isInParentAxes: true
                )
            ).WithTarget(
                CreatureBone.Head, new BoneTarget(position, true, rotation, true, BoneTarget.FULL_WEIGHT, false)
            );

            _composer.Compose(new IPoseLayer[] { layer }, _frame);

            Transform head = _rig.BoneOf(CreatureBone.Head);
            Assert.That(Vector3.Distance(head.position, position), Is.LessThan(POSITION_TOLERANCE));
            Assert.That(Quaternion.Angle(head.rotation, rotation), Is.LessThan(ROTATION_TOLERANCE));
        }

        [Test]
        public void WeaponHand_IsPlacedBeforeTheOtherHandReadsIt()
        {
            HandReader layer = new HandReader();
            _composer.Compose(new IPoseLayer[] { layer }, _frame, CreatureBone.RightHand);

            Transform left = _rig.BoneOf(CreatureBone.LeftHand);
            Vector3 expected = layer.RightPosition + layer.LeftOffset;
            Assert.That(Vector3.Distance(left.position, expected), Is.LessThan(POSITION_TOLERANCE));
        }

        [Test]
        public void AttachmentSocket_IsLeftOutsideTheComposedBones()
        {
            Transform socket = _rig.BoneOf(CreatureBone.WeaponSocket);
            Vector3 localPosition = new Vector3(0.2f, -0.1f, 0.4f);
            socket.localPosition = localPosition;

            _composer.Compose(new IPoseLayer[0], _frame);

            Assert.That(socket.localPosition, Is.EqualTo(localPosition));
        }

        [Test]
        public void ComposingOneBone_LeavesTheOtherBonesAtTheirFrozenPose()
        {
            Transform hips = _rig.BoneOf(CreatureBone.Hips);
            Vector3 frozen = new Vector3(0.2f, 0.8f, -0.1f);
            hips.localPosition = frozen;
            Quaternion wanted = Quaternion.Euler(10f, 15f, 5f);
            TargetLayer layer = new TargetLayer(CreatureBone.Head,
                new BoneTarget(UnityEngine.Vector3.zero, false, wanted, true, BoneTarget.FULL_WEIGHT, false, isInParentAxes: true));

            _composer.ComposeSingleBone(CreatureBone.Head, new IPoseLayer[] { layer }, _frame);

            Assert.That(hips.localPosition, Is.EqualTo(frozen));
            Assert.That(Quaternion.Angle(_rig.BoneOf(CreatureBone.Head).localRotation, wanted), Is.LessThan(ROTATION_TOLERANCE));
        }

        private Transform AddBone(string name, Transform parent, Vector3 position)
        {
            Transform bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            bone.localPosition = position;

            return bone;
        }

        private sealed class RecordingLayer : IPoseLayer
        {
            public readonly List<CreatureBone> Bones = new List<CreatureBone>();

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                Bones.Add(bone);
                target = default;

                return false;
            }
        }

        private sealed class TargetLayer : IPoseLayer
        {
            private readonly Dictionary<CreatureBone, BoneTarget> _targets = new Dictionary<CreatureBone, BoneTarget>();

            public TargetLayer(CreatureBone firstBone, BoneTarget firstTarget)
            {
                _targets.Add(firstBone, firstTarget);
            }

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public TargetLayer WithTarget(CreatureBone bone, BoneTarget target)
            {
                _targets.Add(bone, target);

                return this;
            }

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                return _targets.TryGetValue(bone, out target);
            }
        }

        private sealed class HandReader : IPoseLayer
        {
            public readonly Vector3 RightPosition = new Vector3(1f, 4f, 2f);
            public readonly Vector3 LeftOffset = new Vector3(-0.2f, 0.1f, 0f);

            public PoseLayerKind Kind => PoseLayerKind.OffHand;

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = default;

                if (bone == CreatureBone.RightHand)
                    target = new BoneTarget(RightPosition, true, UnityEngine.Quaternion.identity, false, BoneTarget.FULL_WEIGHT, false);
                else if (bone == CreatureBone.LeftHand)
                    target = new BoneTarget(frame.Rig.BoneOf(CreatureBone.RightHand).position + LeftOffset,
                        true,
                        UnityEngine.Quaternion.identity,
                        false,
                        BoneTarget.FULL_WEIGHT,
                        false
                    );
                else
                    return false;

                return true;
            }
        }
    }
}

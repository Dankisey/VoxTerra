using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    /// <summary>Поза на планере: тело висит под крылом лицом вниз, кисти на перекладине, наклон и крен поворачивают всё вместе.</summary>
    [TestFixture]
    public sealed class GlidePoseTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 120;
        private const float LEAN_TOLERANCE_DEGREES = 6f;
        private const float GRIP_TOLERANCE = 0.05f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float NOSE_UP_DEGREES = 30f;
        private const float BANK_DEGREES = 30f;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const bool IS_ALIVE = false;

        private static readonly CreatureBone[] _posedBones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private readonly List<GameObject> _created = new List<GameObject>();

        private CreatureRigView _rig;
        private CharacterGlidePoseSettings _settings;
        private CharacterGlidePose _pose;
        private CharacterProportions _body;

        [SetUp]
        public void SetUp()
        {
            GameObject root = new GameObject("Glide pose test");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(animation, ANIMATION_PATH);

            _created.Add(root);
            Object.Instantiate(model, root.transform, false);
            _rig = root.AddComponent<CreatureRigView>();
            _rig.Bind(definition);
            _body = CharacterProportions.Of(_rig, 1f, animation);
            _settings = animation.Body.GlidePose;
            _pose = new CharacterGlidePose();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        [Test]
        public void LevelGlide_LiesFaceDownHeadFirstUnderTheWing()
        {
            GlideFrames(Open(0f, 0f), SETTLE_FRAMES);

            Assert.That(TorsoLeanDegrees(), Is.EqualTo(_settings.ProneLeanDegrees).Within(LEAN_TOLERANCE_DEGREES));
            Assert.That(Bone(CreatureBone.Head).position.z, Is.GreaterThan(Bone(CreatureBone.Hips).position.z), "голова впереди");
            Assert.That(_pose.WingPosition.y, Is.GreaterThan(Bone(CreatureBone.Chest).position.y), "крыло над телом");
        }

        [Test]
        public void Hands_HoldTheBar()
        {
            GlideFrames(Open(0f, 0f), SETTLE_FRAMES);

            Vector3 leftGrip = _pose.BarGripOf(LEFT, _body.Scale, _settings);
            Vector3 rightGrip = _pose.BarGripOf(RIGHT, _body.Scale, _settings);

            Assert.That(Vector3.Distance(Bone(CreatureBone.LeftHand).position, leftGrip), Is.LessThan(GRIP_TOLERANCE));
            Assert.That(Vector3.Distance(Bone(CreatureBone.RightHand).position, rightGrip), Is.LessThan(GRIP_TOLERANCE));
            Assert.That(_pose.IsHoldingBar, Is.True);
        }

        [Test]
        public void NoseUp_TiltsTheBodyUpright()
        {
            GlideFrames(Open(NOSE_UP_DEGREES, 0f), SETTLE_FRAMES);

            Assert.That(TorsoLeanDegrees(), Is.EqualTo(_settings.ProneLeanDegrees - NOSE_UP_DEGREES).Within(LEAN_TOLERANCE_DEGREES));
        }

        [Test]
        public void RightBank_LowersTheRightSide()
        {
            GlideFrames(Open(0f, BANK_DEGREES), SETTLE_FRAMES);

            Vector3 wingRight = _pose.WingRotation * Vector3.right;
            Assert.That(wingRight.y, Is.LessThan(0f), "правое крыло ниже");
            Assert.That(Bone(CreatureBone.RightHand).position.y, Is.LessThan(Bone(CreatureBone.LeftHand).position.y));
        }

        [Test]
        public void Legs_TrailBehindTheHips()
        {
            GlideFrames(Open(0f, 0f), SETTLE_FRAMES);

            float hipsZ = Bone(CreatureBone.Hips).position.z;
            Assert.That(Bone(CreatureBone.LeftFoot).position.z, Is.LessThan(hipsZ));
            Assert.That(Bone(CreatureBone.RightFoot).position.z, Is.LessThan(hipsZ));
        }

        [Test]
        public void ClosedGlider_FadesThePoseOut()
        {
            GlideFrames(Open(0f, 0f), SETTLE_FRAMES);
            GlideFrames(default(GlideState), SETTLE_FRAMES);

            Assert.That(_pose.Weight, Is.EqualTo(0f));
            Assert.That(_pose.IsHoldingBar, Is.False);
        }

        [Test]
        public void RestorePose_LeavesNoTrace()
        {
            Transform root = _rig.transform;
            Vector3[] positions = new Vector3[_posedBones.Length];
            Quaternion[] rotations = new Quaternion[_posedBones.Length];

            for (int index = 0; index < _posedBones.Length; index++)
            {
                positions[index] = Bone(_posedBones[index]).localPosition;
                rotations[index] = Bone(_posedBones[index]).localRotation;
            }

            GlideFrames(Open(NOSE_UP_DEGREES, BANK_DEGREES), SETTLE_FRAMES);
            _pose.RestorePose(_rig);

            for (int index = 0; index < _posedBones.Length; index++)
            {
                Assert.That(Vector3.Distance(Bone(_posedBones[index]).localPosition, positions[index]), Is.LessThan(POSITION_TOLERANCE), _posedBones[index].ToString());
                Assert.That(Quaternion.Angle(Bone(_posedBones[index]).localRotation, rotations[index]), Is.LessThan(0.01f), _posedBones[index].ToString());
            }

            Assert.That(root.position.y, Is.EqualTo(0f).Within(POSITION_TOLERANCE), "корень слой не двигает");
        }

        private static GlideState Open(float noseUpDegrees, float bankDegrees)
        {
            return new GlideState
            {
                IsOpen = true,
                Pitch = Mathf.Deg2Rad * noseUpDegrees,
                Bank = Mathf.Deg2Rad * bankDegrees
            };
        }

        private void GlideFrames(GlideState glide, int frames)
        {
            for (int frame = 0; frame < frames; frame++)
            {
                _pose.RestorePose(_rig);
                _pose.Advance(glide, IS_ALIVE, FRAME, _settings);
                _pose.Apply(_rig, _body, _settings);
            }
        }

        private float TorsoLeanDegrees()
        {
            Vector3 torso = Bone(CreatureBone.Neck).position - Bone(CreatureBone.Hips).position;

            return Vector3.Angle(Vector3.up, torso);
        }

        private Transform Bone(CreatureBone bone)
        {
            return _rig.BoneOf(bone);
        }
    }
}

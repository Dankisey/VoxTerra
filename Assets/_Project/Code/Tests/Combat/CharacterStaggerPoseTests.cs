using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Tests.Movement;
using _Project.Code.Tests.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CharacterStaggerPoseTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string PARTS_PATH = "Assets/_Project/Settings/Characters/CharacterPartCatalog.asset";
        private const float FRAME = 1f / 60f;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ANGLE_TOLERANCE = 0.05f;
        private const int REPEATED_FRAMES = 120;
        private const int FADE_STEPS = 8;
        private const float YAW_DEGREES = 37f;
        private const uint START_TICK = 100u;
        private const uint END_TICK = 130u;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.UpperChest, CreatureBone.Neck,
            CreatureBone.LeftShoulder, CreatureBone.RightShoulder,
            CreatureBone.Head, CreatureBone.LeftHand, CreatureBone.RightHand,
            CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private GameObject _root;
        private CreatureRigView _rig;
        private CharacterAssembly _assembly;
        private CharacterAnimationSettings _animation;
        private CharacterStaggerPoseSettings _settings;
        private CharacterStaggerPose _pose;
        private CharacterProportions _body;
        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Character stagger pose test");
            _root.transform.position = Vector3.up * MovementTestWorld.GROUND_HEIGHT;
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            CharacterPartCatalog parts = AssetDatabase.LoadAssetAtPath<CharacterPartCatalog>(PARTS_PATH);
            _animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(parts, PARTS_PATH);
            Assert.IsNotNull(_animation, ANIMATION_PATH);

            Object.Instantiate(model, _root.transform, false);
            _rig = _root.AddComponent<CreatureRigView>();
            _rig.Bind(definition);
            _assembly = new CharacterAssembler(parts, null).Assemble(_rig, AppearanceSet.FromPreset(parts.DefaultPreset));
            _body = CharacterProportions.Of(_rig, 1f, _animation);
            _settings = new CharacterStaggerPoseSettings();
            _pose = new CharacterStaggerPose();
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);

            _world?.Dispose();
        }

        [Test]
        public void NeutralPose_DoesNotChangeAnyBoneOrTheRoot()
        {
            PoseSnapshot[] before = Snapshot();
            Vector3 rootPosition = _root.transform.position;

            _pose.Advance(false, true, false, 0f, FRAME, _settings);
            PlaceFromRest();

            Assert.AreEqual(0f, _pose.Weight);
            AssertPoseMatches(before);
            Assert.AreEqual(rootPosition, _root.transform.position);
        }

        [TestCase(0.75f)]
        [TestCase(1f)]
        [TestCase(1.5f)]
        public void GroundedStagger_SitsWithHandsOnTheGroundAndFeetInFront(float scale)
        {
            SetScaleAndYaw(scale);
            Vector3 rootPosition = _root.transform.position;
            Quaternion rootRotation = _root.transform.rotation;

            SitFully();

            Transform hips = _rig.BoneOf(CreatureBone.Hips);
            Vector3 hipInRoot = _root.transform.InverseTransformPoint(hips.position);

            Assert.Less(hipInRoot.y, _rig.RestPositionOf(CreatureBone.Hips).y * 0.5f);
            Assert.Less(hipInRoot.z, 0f);
            Assert.IsTrue(_pose.IsSupportingGround);

            AssertSupportingHand(CreatureBone.LeftHand, "HandLeft", scale);
            AssertSupportingHand(CreatureBone.RightHand, "HandRight", scale);

            foreach (CreatureBone footBone in new[] { CreatureBone.LeftFoot, CreatureBone.RightFoot })
            {
                Vector3 footInRoot = _root.transform.InverseTransformPoint(_rig.BoneOf(footBone).position);

                Assert.Greater(footInRoot.z, 0f, "стопа не вынесена вперёд");
            }

            AssertReachLimits();
            Assert.AreEqual(rootPosition, _root.transform.position, "поза двигает корень");
            Assert.LessOrEqual(Quaternion.Angle(rootRotation, _root.transform.rotation), ANGLE_TOLERANCE);
        }

        [Test]
        public void SeatedTorso_StaysCloserToUprightThanHorizontal()
        {
            SitFully();
            Transform hips = _rig.BoneOf(CreatureBone.Hips);
            Transform chest = _rig.BoneOf(CreatureBone.UpperChest);
            float lean = Vector3.Angle(_root.transform.up, chest.position - hips.position);

            Assert.That(lean, Is.GreaterThan(10f).And.LessThan(40f), "посадка должна слегка откидывать корпус, а не укладывать его");
            AssertSupportingHand(CreatureBone.LeftHand, "HandLeft", 1f);
            AssertSupportingHand(CreatureBone.RightHand, "HandRight", 1f);
        }

        [Test]
        public void SittingAndStanding_BlendSmoothlyAndReturnToTheOrdinaryPose()
        {
            PoseSnapshot[] before = Snapshot();
            float previousWeight = 0f;
            float entryStep = _settings.SitDownSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                RigRest.Place(_rig);
                _pose.Advance(true, true, false, 0f, entryStep, _settings);
                PlaceFromRest();

                Assert.Greater(_pose.Weight, previousWeight);
                AssertReachLimits();
                previousWeight = _pose.Weight;
            }

            Assert.That(_pose.Weight, Is.EqualTo(1f).Within(POSITION_TOLERANCE));
            float exitStep = _settings.StandUpSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                RigRest.Place(_rig);
                _pose.Advance(false, true, false, 0f, exitStep, _settings);
                PlaceFromRest();

                Assert.Less(_pose.Weight, previousWeight);
                previousWeight = _pose.Weight;
            }

            Assert.That(_pose.Weight, Is.EqualTo(0f).Within(POSITION_TOLERANCE));
            AssertPoseMatches(before);
            Assert.IsFalse(_pose.IsSupportingGround);
        }

        [Test]
        public void ContinuedStagger_DoesNotAccumulatePositionsOrTurns()
        {
            SitFully();
            PoseSnapshot[] seated = Snapshot();

            for (int frame = 0; frame < REPEATED_FRAMES; frame++)
            {
                _pose.Advance(true, true, false, 0f, FRAME, _settings);
                PlaceFromRest();
            }

            AssertPoseMatches(seated);
        }

        [Test]
        public void NewAction_TakesTheHandsAndBodyFromTheReleasingSeat()
        {
            SitFully();
            RigRest.Place(_rig);
            Transform rightHand = _rig.BoneOf(CreatureBone.RightHand);
            rightHand.localPosition += Vector3.forward;
            PoseSnapshot[] newAction = Snapshot();

            _pose.Advance(false, true, false, 1f, FRAME, _settings);
            PlaceIfShown();

            Assert.AreEqual(0f, _pose.Weight, "сидячая добавка перебивает новое действие");
            Assert.IsFalse(_pose.IsSupportingGround, "новое действие не может взять оружие");
            AssertPoseMatches(newAction);
        }

        [Test]
        public void AirborneStagger_DoesNotPretendToSitOnTheGround()
        {
            PoseSnapshot[] before = Snapshot();

            _pose.Advance(true, false, false, 0f, _settings.SitDownSeconds, _settings);
            PlaceFromRest();

            Assert.AreEqual(0f, _pose.Weight);
            Assert.IsFalse(_pose.IsSupportingGround);
            AssertPoseMatches(before);

            _pose.Advance(true, true, false, 0f, _settings.SitDownSeconds, _settings);

            Assert.AreEqual(1f, _pose.Weight, "приземлившийся ошеломлённый персонаж не садится");
        }

        [Test]
        public void PhaseEnd_StartsStandingUpInsteadOfKeepingTheStaleSeatedPose()
        {
            CombatActionState action = new CombatActionState
            {
                ActionId = (ushort)CombatActionId.None,
                PhaseIndex = (byte)CombatActionPhase.Stagger,
                PhaseStartedAtTick = START_TICK,
                PhaseEndsAtTick = END_TICK
            };
            bool isActive = StaggerPresentationRules.IsActiveAt(action, false, END_TICK - 1u);

            _pose.Advance(isActive, true, false, 0f, _settings.SitDownSeconds, _settings);

            Assert.AreEqual(1f, _pose.Weight);

            isActive = StaggerPresentationRules.IsActiveAt(action, false, END_TICK);
            _pose.Advance(isActive, true, false, 0f, FRAME, _settings);

            Assert.That(_pose.Weight, Is.GreaterThan(0f).And.LessThan(1f));
        }

        [Test]
        public void CircularHeadMotion_RemainsSeparateAndDeathResetRemovesBothLayers()
        {
            PoseSnapshot[] before = Snapshot();
            StaggerHeadMotion headMotion = new StaggerHeadMotion();
            StaggerHeadSettings headSettings = new StaggerHeadSettings();

            SitFully();
            Transform head = _rig.BoneOf(CreatureBone.Head);
            Quaternion seatedHead = head.rotation;
            headMotion.Advance(true, headSettings.FadeInSeconds, headSettings);
            headMotion.Apply(_rig);

            Assert.Greater(Quaternion.Angle(seatedHead, head.rotation), ANGLE_TOLERANCE, "сидячая поза погасила круговое движение головы");

            headMotion.Reset(_rig);
            _pose.Reset();
            _pose.Advance(true, true, true, 0f, FRAME, _settings);
            PlaceFromRest();

            Assert.AreEqual(0f, _pose.Weight);
            Assert.IsFalse(_pose.IsSupportingGround);
            AssertPoseMatches(before);
        }

        /// <summary>Как сборщик кадра без слоёв ниже: от позы покоя, поза — если видна.</summary>
        private void PlaceFromRest()
        {
            RigRest.Place(_rig);
            PlaceIfShown();
        }

        private void PlaceIfShown()
        {
            if (_pose.IsShown)
                _pose.PlaceOver(_rig, _body, _settings, _world);
        }

        private void SitFully()
        {
            _pose.Advance(true, true, false, 0f, _settings.SitDownSeconds, _settings);
            PlaceFromRest();
            _assembly.FitTorso();
        }

        private void SetScaleAndYaw(float scale)
        {
            _root.transform.localScale = Vector3.one * scale;
            _root.transform.rotation = Quaternion.Euler(0f, YAW_DEGREES, 0f);
            _body = CharacterProportions.Of(_rig, scale, _animation);
        }

        private void AssertSupportingHand(CreatureBone bone, string partName, float scale)
        {
            Transform hand = _rig.BoneOf(bone);
            Vector3 handInRoot = _root.transform.InverseTransformPoint(hand.position);
            MeshRenderer part = FindPart(partName);

            Assert.Less(handInRoot.z, 0f, "кисть не за спиной");
            Assert.That(part.bounds.min.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(POSITION_TOLERANCE * scale), "ладонь не на земле");
        }

        private MeshRenderer FindPart(string partName)
        {
            foreach (MeshRenderer renderer in _assembly.Renderers)
            {
                if (renderer.name == partName)
                    return renderer;
            }

            Assert.Fail("нет части " + partName);

            return null;
        }

        private void AssertReachLimits()
        {
            AssertJointReach(CreatureBone.LeftHand, CreatureBone.LeftUpperArm, _body.ArmReach);
            AssertJointReach(CreatureBone.RightHand, CreatureBone.RightUpperArm, _body.ArmReach);
            AssertJointReach(CreatureBone.LeftFoot, CreatureBone.Hips, _body.LegReach);
            AssertJointReach(CreatureBone.RightFoot, CreatureBone.Hips, _body.LegReach);
        }

        private void AssertJointReach(CreatureBone endpoint, CreatureBone joint, float reach)
        {
            float distance = Vector3.Distance(_rig.BoneOf(endpoint).position, _rig.BoneOf(joint).position);

            Assert.LessOrEqual(distance, reach + POSITION_TOLERANCE, "растянута конечность " + endpoint);
        }

        private PoseSnapshot[] Snapshot()
        {
            PoseSnapshot[] result = new PoseSnapshot[_bones.Length];

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = _rig.BoneOf(_bones[index]);

                result[index] = new PoseSnapshot { Position = bone.localPosition, Rotation = bone.localRotation };
            }

            return result;
        }

        private void AssertPoseMatches(PoseSnapshot[] expected)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = _rig.BoneOf(_bones[index]);

                Assert.LessOrEqual(Vector3.Distance(expected[index].Position, bone.localPosition), POSITION_TOLERANCE, "позиция " + _bones[index]);
                Assert.LessOrEqual(Quaternion.Angle(expected[index].Rotation, bone.localRotation), ANGLE_TOLERANCE, "поворот " + _bones[index]);
            }
        }

        private struct PoseSnapshot
        {
            public Vector3 Position;
            public Quaternion Rotation;
        }
    }
}

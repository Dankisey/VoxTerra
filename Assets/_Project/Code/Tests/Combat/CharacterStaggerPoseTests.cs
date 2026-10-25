using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Combat.Stagger;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Tests.Characters;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Editor.Content;
using _Project.Code.EntryPoint.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Combat
{
    [TestFixture]
    public sealed class CharacterStaggerPoseTests
    {
        private const float FRAME = 1f / 60f;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float ANGLE_TOLERANCE = 0.05f;
        private const int REPEATED_FRAMES = 120;
        private const int FADE_STEPS = 8;
        private const float YAW_DEGREES = 37f;
        private const uint START_TICK = 100u;
        private const uint END_TICK = 130u;

        private const float MAX_SEAT_HAND_DISTANCE = 3f;

        private readonly Vector3 _stretchedHand = new Vector3(0.3f, 1.2f, 0.9f);

        private readonly CreatureBone[] _bones =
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
        private StaggerSeatFader _fader;
        private PoseTrackLayer _layer;
        private IPoseLayer[] _layers;
        private PoseComposer _composer;
        private CharacterProportions _body;
        private MovementTestWorld _world;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly RigRest _rigRest;
        private readonly StaggerPresentationRules _staggerPresentationRules;
        private readonly BonePlacement _bonePlacement = new BonePlacement();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        private readonly TestContentFinder _contentFinder = new TestContentFinder();
        public CharacterStaggerPoseTests()
        {
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _rigRest = _testComposition.Get<RigRest>();
            _staggerPresentationRules = _testComposition.Get<StaggerPresentationRules>();
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Character stagger pose test");
            _root.transform.position = Vector3.up * MovementTestWorld.GROUND_HEIGHT;
            GameplayAssets gameplayAssets = _contentFinder.LoadGameplayAssets();
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(TestAssetPaths.CHARACTER_RIG_MODEL);
            CreatureRigDefinition definition = gameplayAssets.CharacterRig;
            CharacterPartCatalog parts = gameplayAssets.CharacterCatalog;
            _animation = gameplayAssets.CharacterAnimation;

            Assert.IsNotNull(model, TestAssetPaths.CHARACTER_RIG_MODEL);
            Assert.IsNotNull(definition, "GameplayAssets has no character rig");
            Assert.IsNotNull(parts, "GameplayAssets has no character part catalog");
            Assert.IsNotNull(_animation, "GameplayAssets has no character animation");

            Object.Instantiate(model, _root.transform, false);
            _rig = _testComposition.AddComponent<CreatureRigView>(_root);
            _rig.Bind(definition);
            _assembly = new CharacterAssembler(parts, null,
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                damageFlashPainterDependency: _testComposition.Get<DamageFlashPainter>(),
                humanRestSizeReaderDependency: _testComposition.Get<HumanRestSizeReader>(),
                partPicker: _testComposition.Get<AppearancePartPicker>(),
                colorGroupPainter: _testComposition.Get<ColorGroupPainter>()
            ).Assemble(_rig, parts.DefaultAppearance);
            _body = _characterProportionCalculator.Of(_rig, 1f, _animation);
            _settings = _animation.Body.StaggerPose;
            Assert.IsNotNull(_settings.Seat, "Seated pose has no track");

            _fader = new StaggerSeatFader();
            _layer = new PoseTrackLayer(PoseLayerKind.StaggerSeat, new FootPlacement(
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
                    movementStepDependency: _testComposition.Get<MovementStep>(),
                    pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                    stepLayoutCalculatorDependency: _testComposition.Get<StepLayoutCalculator>(),
                    bonePlacementDependency: _bonePlacement,
                    dodgePoseDependency: _dodgePose
                ),
                bonePlacementDependency: _testComposition.Get<BonePlacement>(),
                bowMotionDependency: _testComposition.Get<BowMotion>(),
                footReachDependency: _testComposition.Get<FootReach>(),
                pairGroundProbeDependency: _testComposition.Get<PairGroundProbe>(),
                partTurnDependency: _testComposition.Get<PartTurn>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                torsoTurnDependency: _testComposition.Get<TorsoTurn>());
            _layers = new IPoseLayer[] { _layer };
            _composer = new PoseComposer(boneBlenderDependency: _testComposition.Get<BoneBlender>());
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

            _fader.Advance(false, true, false, 0f, FRAME, _settings);
            PlaceFromRest();

            Assert.AreEqual(0f, _fader.Weight);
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
            Assert.IsTrue(_fader.IsSupportingGround);

            AssertSupportingHand(CreatureBone.LeftHand, "HandLeft", scale);
            AssertSupportingHand(CreatureBone.RightHand, "HandRight", scale);

            foreach (CreatureBone footBone in new[] { CreatureBone.LeftFoot, CreatureBone.RightFoot })
            {
                Vector3 footInRoot = _root.transform.InverseTransformPoint(_rig.BoneOf(footBone).position);

                Assert.Greater(footInRoot.z, 0f, "Foot is not forward");
            }

            AssertReachLimits();
            Assert.AreEqual(rootPosition, _root.transform.position, "Pose moves the root");
            Assert.LessOrEqual(Quaternion.Angle(rootRotation, _root.transform.rotation), ANGLE_TOLERANCE);
        }

        [Test]
        public void SeatedTorso_StaysCloserToUprightThanHorizontal()
        {
            SitFully();
            Transform hips = _rig.BoneOf(CreatureBone.Hips);
            Transform chest = _rig.BoneOf(CreatureBone.UpperChest);
            float lean = Vector3.Angle(_root.transform.up, chest.position - hips.position);

            Assert.That(lean, Is.GreaterThan(10f).And.LessThan(40f), "Seated pose should lean back slightly rather than lie down");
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
                _rigRest.Place(_rig);
                _fader.Advance(true, true, false, 0f, entryStep, _settings);
                PlaceFromRest();

                Assert.Greater(_fader.Weight, previousWeight);
                previousWeight = _fader.Weight;
            }

            Assert.That(_fader.Weight, Is.EqualTo(1f).Within(POSITION_TOLERANCE));
            AssertReachLimits();
            float exitStep = _settings.StandUpSeconds / FADE_STEPS;

            for (int step = 0; step < FADE_STEPS; step++)
            {
                _rigRest.Place(_rig);
                _fader.Advance(false, true, false, 0f, exitStep, _settings);
                PlaceFromRest();

                Assert.Less(_fader.Weight, previousWeight);
                previousWeight = _fader.Weight;
            }

            Assert.That(_fader.Weight, Is.EqualTo(0f).Within(POSITION_TOLERANCE));
            AssertPoseMatches(before);
            Assert.IsFalse(_fader.IsSupportingGround);
        }

        [Test]
        public void SeatStart_MovesAStretchedHandOnlyByItsWeight()
        {
            Vector3 stretched = _root.transform.TransformPoint(_stretchedHand);
            IPoseLayer[] layers = { new FixedHandLayer(CreatureBone.RightHand, stretched), _layer };

            _fader.Advance(true, true, false, 0f, FRAME, _settings);
            ShowSeat();
            _composer.Compose(layers, Frame(), CreatureBone.RightHand);

            float moved = Vector3.Distance(stretched, _rig.BoneOf(CreatureBone.RightHand).position);

            Assert.Greater(Vector3.Distance(stretched, _rig.BoneOf(CreatureBone.RightUpperArm).position), _body.ArmReach);
            Assert.LessOrEqual(moved, _fader.Weight * MAX_SEAT_HAND_DISTANCE, "Hand snapped at the start of sitting");
        }

        [Test]
        public void ContinuedStagger_DoesNotAccumulatePositionsOrTurns()
        {
            SitFully();
            PoseSnapshot[] seated = Snapshot();

            for (int frame = 0; frame < REPEATED_FRAMES; frame++)
            {
                _fader.Advance(true, true, false, 0f, FRAME, _settings);
                PlaceFromRest();
            }

            AssertPoseMatches(seated);
        }

        [Test]
        public void NewAction_TakesTheHandsAndBodyFromTheReleasingSeat()
        {
            SitFully();

            _fader.Advance(false, true, false, 1f, FRAME, _settings);
            ShowSeat();

            Assert.AreEqual(0f, _fader.Weight, "Seated layer overrides the new action");
            Assert.IsFalse(_fader.IsSupportingGround, "New action cannot take the weapon");

            foreach (CreatureBone bone in _bones)
                Assert.IsFalse(_layer.TryGetTarget(bone, Frame(), out _), "Seated pose holds bone " + bone);
        }

        [Test]
        public void AirborneStagger_DoesNotPretendToSitOnTheGround()
        {
            PoseSnapshot[] before = Snapshot();

            _fader.Advance(true, false, false, 0f, _settings.SitDownSeconds, _settings);
            PlaceFromRest();

            Assert.AreEqual(0f, _fader.Weight);
            Assert.IsFalse(_fader.IsSupportingGround);
            AssertPoseMatches(before);

            _fader.Advance(true, true, false, 0f, _settings.SitDownSeconds, _settings);

            Assert.AreEqual(1f, _fader.Weight, "Grounded staggered character does not sit");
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
            bool isActive = _staggerPresentationRules.IsActiveAt(action, false, END_TICK - 1u);

            _fader.Advance(isActive, true, false, 0f, _settings.SitDownSeconds, _settings);

            Assert.AreEqual(1f, _fader.Weight);

            isActive = _staggerPresentationRules.IsActiveAt(action, false, END_TICK);
            _fader.Advance(isActive, true, false, 0f, FRAME, _settings);

            Assert.That(_fader.Weight, Is.GreaterThan(0f).And.LessThan(1f));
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
            IPoseLayer[] seatedLayers = { _layer, new StaggerHeadLayer(headMotion) };
            _composer.Compose(seatedLayers, Frame(), CreatureBone.RightHand);

            Assert.Greater(Quaternion.Angle(seatedHead, head.rotation), ANGLE_TOLERANCE, "Seated pose suppressed circular head motion");

            headMotion.Reset();
            _fader.Reset();
            _fader.Advance(true, true, true, 0f, FRAME, _settings);
            PlaceFromRest();

            Assert.AreEqual(0f, _fader.Weight);
            Assert.IsFalse(_fader.IsSupportingGround);
            AssertPoseMatches(before);
        }

        private void PlaceFromRest()
        {
            _rigRest.Place(_rig);
            ShowSeat();
            _composer.Compose(_layers, Frame(), CreatureBone.RightHand);
        }

        private void ShowSeat()
        {
            _layer.ShowAt(
                _settings.Seat,
                CharacterStaggerPoseSettings.SEAT_PHASE,
                CharacterStaggerPoseSettings.SEAT_PHASE_SHARE,
                _fader.Weight,
                new PoseTrackHands(_Project.Code.Shared.Characters.CreatureBone.RightHand, PoseTrackGrip.EmptyHands, UnityEngine.Quaternion.identity)
            );
        }

        private PoseFrame Frame()
        {
            return new PoseFrame(new HumanoidPoseInput(), _rig, _body, 0f, 0f, 0f, _world, _animation,
                movementStepDependency: _testComposition.Get<MovementStep>()
            );
        }

        private void SitFully()
        {
            _fader.Advance(true, true, false, 0f, _settings.SitDownSeconds, _settings);
            PlaceFromRest();
            _assembly.FitTorso();
        }

        private void SetScaleAndYaw(float scale)
        {
            _root.transform.localScale = Vector3.one * scale;
            _root.transform.rotation = Quaternion.Euler(0f, YAW_DEGREES, 0f);
            _body = _characterProportionCalculator.Of(_rig, scale, _animation);
        }

        private void AssertSupportingHand(CreatureBone bone, string partName, float scale)
        {
            Transform hand = _rig.BoneOf(bone);
            Vector3 handInRoot = _root.transform.InverseTransformPoint(hand.position);
            MeshRenderer part = FindPart(partName);

            Assert.Less(handInRoot.z, 0f, "Hand is not behind the back");
            Assert.That(part.bounds.min.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(POSITION_TOLERANCE * scale), "Palm is not on the ground");
        }

        private MeshRenderer FindPart(string partName)
        {
            foreach (MeshRenderer renderer in _assembly.Renderers)
            {
                if (renderer.name == partName)
                    return renderer;
            }

            Assert.Fail("Missing part " + partName);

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

            Assert.LessOrEqual(distance, reach + POSITION_TOLERANCE, "Limb is stretched: " + endpoint);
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

                Assert.LessOrEqual(Vector3.Distance(expected[index].Position, bone.localPosition), POSITION_TOLERANCE, "Position " + _bones[index]);
                Assert.LessOrEqual(Quaternion.Angle(expected[index].Rotation, bone.localRotation), ANGLE_TOLERANCE, "Rotation " + _bones[index]);
            }
        }

        private sealed class FixedHandLayer : IPoseLayer
        {
            private readonly CreatureBone _hand;
            private readonly Vector3 _point;

            public FixedHandLayer(CreatureBone hand, Vector3 point)
            {
                _hand = hand;
                _point = point;
            }

            public PoseLayerKind Kind => PoseLayerKind.BodyMotion;

            public bool TryGetTarget(CreatureBone bone, in PoseFrame frame, out BoneTarget target)
            {
                target = new BoneTarget(_point, true, UnityEngine.Quaternion.identity, false, BoneTarget.FULL_WEIGHT, false);

                return bone == _hand;
            }
        }

        private struct PoseSnapshot
        {
            public Vector3 Position;
            public Quaternion Rotation;
        }
    }
}

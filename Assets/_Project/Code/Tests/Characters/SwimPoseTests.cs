using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Infrastructure;
using _Project.Code.Tests.Infrastructure;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Shared.Gameplay.Features.Movement;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class SwimPoseTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string WEREWOLF_PATH = "Assets/_Project/Settings/Creatures/Werewolf/Werewolf.asset";
        private const float FRAME = 1f / 60f;
        private const int SETTLE_FRAMES = 120;
        private const float SWIM_SPEED = 4.8f;
        private const float LEAN_TOLERANCE_DEGREES = 6f;
        private const float POSITION_TOLERANCE = 0.0001f;
        private const float STROKE_TRAVEL = 0.2f;

        private const float FEET_BELOW_HIPS = 0.1f;

        private const float CLOSE_FEET_SHARE = 0.8f;

        private const float LOWEST_FEET_SHARE = 0.6f;
        private const float FULL_ACTION = 1f;
        private const float NO_ACTION = 0f;
        private const bool IS_SWIMMING = true;
        private const bool IS_ALIVE = false;
        private const bool AT_SURFACE = false;
        private const bool UNDER_WATER = true;

        private readonly CreatureBone[] _posedBones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Neck, CreatureBone.Head,
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private readonly List<GameObject> _created = new List<GameObject>();

        private CreatureRigView _rig;
        private GameObjectFactory _objects;
        private CharacterAnimationSettings _animation;
        private CharacterSwimPoseSettings _settings;
        private CharacterSwimPose _pose;
        private CharacterProportions _body;
        private MovementTestWorld _world;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly CreaturePoser _creaturePoser;
        private readonly RigRest _rigRest;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly PoseTrackSampler _poseTrackSampler;
        private readonly WallLimbReach _wallLimbReach;
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public SwimPoseTests()
        {
            _footReach = _testComposition.Get<FootReach>();
            _posePartGeometryFactory = _testComposition.Get<PosePartGeometryFactory>();
            _poseTrackSampler = _testComposition.Get<PoseTrackSampler>();
            _wallLimbReach = _testComposition.Get<WallLimbReach>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _creaturePoser = _testComposition.Get<CreaturePoser>();
            _rigRest = _testComposition.Get<RigRest>();
        }

        [SetUp]
        public void SetUp()
        {
            _objects = new GameObjectFactory(new PreloadedAssetsLoader());
            GameObject root = new GameObject("Swim pose test");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            _animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(_animation, ANIMATION_PATH);

            _created.Add(root);
            Object.Instantiate(model, root.transform, false);
            _rig = _testComposition.AddComponent<CreatureRigView>(root);
            _rig.Bind(definition);
            _body = _characterProportionCalculator.Of(_rig, 1f, _animation);
            _settings = _animation.Body.SwimPose;
            _pose = new CharacterSwimPose(
                movementStepDependency: _testComposition.Get<MovementStep>(),
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                poseTrackSamplerDependency: _poseTrackSampler,
                wallLimbReachDependency: _wallLimbReach
            );
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
            _objects.Dispose();
            _world.Dispose();
        }

        [Test]
        public void SwimmingAtTheSurface_LeansToTheSurfaceLimitWithTheHeadAboveTheBody()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            Assert.That(TorsoLeanDegrees(), Is.EqualTo(_settings.SurfaceMaxLeanDegrees).Within(LEAN_TOLERANCE_DEGREES));
            Assert.That(Bone(CreatureBone.Head).position.y, Is.GreaterThan(Bone(CreatureBone.Hips).position.y));
        }

        [Test]
        public void DivingStraightDown_GoesHeadFirst()
        {
            SwimFrames(Vector3.down * _animation.Body.SwimPose.FullStrokeSpeed, UNDER_WATER, NO_ACTION, SETTLE_FRAMES);

            Assert.That(TorsoLeanDegrees(), Is.GreaterThan(180f - LEAN_TOLERANCE_DEGREES * 2f));
            Assert.That(Bone(CreatureBone.Neck).position.y, Is.LessThan(Bone(CreatureBone.Hips).position.y));
        }

        [Test]
        public void TreadingInPlace_StaysUprightWithHandsInFrontOfTheChest()
        {
            SwimFrames(Vector3.zero, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            float chestZ = Bone(CreatureBone.Chest).position.z;
            float treadLean = MotionOf(_pose.FirstPhase, PosePart.Hips).From.LeanDegrees;
            Assert.That(TorsoLeanDegrees(), Is.EqualTo(treadLean).Within(LEAN_TOLERANCE_DEGREES));
            Assert.That(Bone(CreatureBone.LeftHand).position.z, Is.GreaterThan(chestZ));
            Assert.That(Bone(CreatureBone.RightHand).position.z, Is.GreaterThan(chestZ));
        }

        [Test]
        public void Strokes_MoveTheArmsInTurnAlongTheBody()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float leftBefore = AlongTorso(CreatureBone.LeftHand);
            float rightBefore = AlongTorso(CreatureBone.RightHand);

            int halfStrokeFrames = Mathf.RoundToInt(_settings.StrokeSeconds * 0.5f / FRAME);
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, halfStrokeFrames);
            float leftAfter = AlongTorso(CreatureBone.LeftHand);

            Assert.That(Mathf.Abs(leftAfter - leftBefore), Is.GreaterThan(STROKE_TRAVEL), "arm strokes along body");
            Assert.That(Mathf.Abs(rightBefore - leftBefore), Is.GreaterThan(STROKE_TRAVEL), "arms are out of phase");
        }

        [Test]
        public void Strike_TakesTheSwimmerOutOfTheSwimmingPose()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, SETTLE_FRAMES);

            Assert.That(_pose.Weight, Is.EqualTo(0f));
            Assert.That(_pose.IsStroking, Is.False);
        }

        [Test]
        public void Strike_KeepsTheLegsKicking()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, SETTLE_FRAMES);
            Quaternion first = Bone(CreatureBone.LeftFoot).localRotation;
            float widestTurn = 0f;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, 1);
                widestTurn = Mathf.Max(widestTurn, Quaternion.Angle(first, Bone(CreatureBone.LeftFoot).localRotation));
            }

            Assert.That(_pose.LegsWeight, Is.EqualTo(1f));
            float kickDegrees = MotionOf(_pose.SecondPhase, PosePart.LeftFoot).AngleCycles[0].PositiveAmplitude;
            Assert.That(widestTurn, Is.GreaterThan(kickDegrees), "foot rotates during kick");
        }

        [Test]
        public void LyingSwimmer_KeepsTheFeetBelowTheHipsInTheWater()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            float hips = Bone(CreatureBone.Hips).position.y;
            float lowestAllowed = hips - _body.LegReach * LOWEST_FEET_SHARE;

            Assert.That(Bone(CreatureBone.LeftFoot).position.y, Is.InRange(lowestAllowed, hips - FEET_BELOW_HIPS));
            Assert.That(Bone(CreatureBone.RightFoot).position.y, Is.InRange(lowestAllowed, hips - FEET_BELOW_HIPS));
        }

        [TestCase(0f)]
        [TestCase(SWIM_SPEED)]
        public void Swimmer_KeepsTheFeetCloseToTheBody(float speed)
        {
            SwimFrames(Vector3.forward * speed, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);

            Vector3 hips = Bone(CreatureBone.Hips).position;

            Assert.That(Vector3.Distance(Bone(CreatureBone.LeftFoot).position, hips), Is.LessThan(_body.LegReach * CLOSE_FEET_SHARE));
            Assert.That(Vector3.Distance(Bone(CreatureBone.RightFoot).position, hips), Is.LessThan(_body.LegReach * CLOSE_FEET_SHARE));
        }

        [Test]
        public void Swimmer_BobsUpAndDownOnTheWater()
        {
            SwimFrames(Vector3.zero, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            int bobFrames = Mathf.CeilToInt(_settings.BobSeconds / FRAME);

            for (int frame = 0; frame < bobFrames; frame++)
            {
                SwimFrames(Vector3.zero, AT_SURFACE, NO_ACTION, 1);
                float height = Bone(CreatureBone.Hips).position.y;
                lowest = Mathf.Min(lowest, height);
                highest = Mathf.Max(highest, height);
            }

            float bobHeight = MotionOf(_pose.FirstPhase, PosePart.Hips).PointCycles[0].PositiveAmplitude.y;
            Assert.That(highest - lowest, Is.GreaterThan(bobHeight), "body does not stand upright in water");
        }

        [Test]
        public void Kick_MovesTheFootAlongTheBodyAsWellAsTurningIt()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float lowest = float.MaxValue;
            float highest = float.MinValue;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, 1);
                float height = Bone(CreatureBone.LeftFoot).position.y;
                lowest = Mathf.Min(lowest, height);
                highest = Mathf.Max(highest, height);
            }

            float kickTravel = MotionOf(_pose.SecondPhase, PosePart.LeftFoot).PointCycles[0].PositiveAmplitude.z;
            Assert.That(highest - lowest, Is.GreaterThan(kickTravel), "foot moves as well as rotates");
        }

        [Test]
        public void TurnedHips_KickAlongTheHipsNotTheRoot()
        {
            Transform hips = Bone(CreatureBone.Hips);
            Quaternion turned = Quaternion.Euler(0f, 90f, 0f) * hips.rotation;
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minZ = float.MaxValue;
            float maxZ = float.MinValue;

            for (int frame = 0; frame < SETTLE_FRAMES; frame++)
            {
                _rigRest.Place(_rig);
                hips.rotation = turned;
                _pose.Advance(IS_SWIMMING, IS_ALIVE, FULL_ACTION, _rig.transform.position, _rig.transform.rotation, AT_SURFACE, FRAME, _settings);
                PlaceIfShown();

                Vector3 foot = Bone(CreatureBone.LeftFoot).position - hips.position;
                minX = Mathf.Min(minX, foot.x);
                maxX = Mathf.Max(maxX, foot.x);
                minZ = Mathf.Min(minZ, foot.z);
                maxZ = Mathf.Max(maxZ, foot.z);
            }

            Assert.That(maxX - minX, Is.GreaterThan(maxZ - minZ), "not a sidestep along root");
        }

        [Test]
        public void StrikeStart_StraightensTheBodyGradually()
        {
            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, NO_ACTION, SETTLE_FRAMES);
            float before = _pose.Weight;

            SwimFrames(Vector3.forward * SWIM_SPEED, AT_SURFACE, FULL_ACTION, 1);

            Assert.That(before, Is.EqualTo(1f));
            Assert.That(_pose.Weight, Is.GreaterThan(0.9f), "body barely straightens in one frame");
        }

        [Test]
        public void Werewolf_PaddlesWithItsPawsWhileSwimming()
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(WEREWOLF_PATH);
            Assert.IsNotNull(species, WEREWOLF_PATH);

            Vector3 feet = new Vector3(0f, MovementTestWorld.GROUND_HEIGHT + 3f, 0f);
            CreatureBody wolf = new CreatureAssembler(null, _objects,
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
            ).Assemble(species, feet, Quaternion.identity);
            _created.Add(wolf.Root);
            Transform frontPaw = wolf.Rig.BoneOf(wolf.FootBones[0]);
            float lowest = float.MaxValue;
            float highest = float.MinValue;
            Vector3 previous = Vector3.zero;
            int forwardWhileHigh = 0;
            int backwardWhileHigh = 0;

            for (int frame = 0; frame < SETTLE_FRAMES * 2; frame++)
            {
                _creaturePoser.Pose(wolf, true, FRAME, _world, isSwimming: true);

                Transform wolfHips = wolf.Rig.BoneOf(wolf.Rig.Definition.RootBone);
                Vector3 local = wolf.Root.transform.InverseTransformPoint(frontPaw.position) - wolf.Root.transform.InverseTransformPoint(wolfHips.position);
                bool isSettled = frame >= SETTLE_FRAMES;

                if (isSettled)
                {
                    lowest = Mathf.Min(lowest, local.y);
                    highest = Mathf.Max(highest, local.y);
                    bool isHigh = local.y > (lowest + highest) * 0.5f;
                    float forwardStep = local.z - previous.z;

                    if (isHigh && forwardStep > 0f)
                        forwardWhileHigh++;
                    else if (isHigh && forwardStep < 0f)
                        backwardWhileHigh++;
                }

                previous = local;
            }

            Assert.That(wolf.Swim.Weight, Is.EqualTo(1f));
            Assert.That(highest - lowest, Is.GreaterThan(species.Swim.FrontLift), "front paw strokes up and down");
            Assert.That(highest - lowest, Is.LessThan(species.Swim.FrontReach), "but mainly back and forth at nearly the same height");
            Assert.That(forwardWhileHigh, Is.GreaterThan(backwardWhileHigh * 2), "paw moves forward at top and strokes backward at bottom");

            Vector3 toes = frontPaw.rotation * Quaternion.Inverse(wolf.Rig.RestRotationOf(wolf.FootBones[0])) * Vector3.forward;
            Assert.That(toes.y, Is.LessThan(-0.3f), "paw points toes down in water");
        }

        private void PlaceIfShown()
        {
            if (_pose.IsShown)
                _pose.PlaceOver(_rig, _body, _settings);
        }

        private void SwimFrames(Vector3 velocity, bool isHeadUnderWater, float actionWeight, int frames)
        {
            Transform root = _rig.transform;

            for (int frame = 0; frame < frames; frame++)
            {
                _rigRest.Place(_rig);
                root.position += velocity * FRAME;
                _pose.Advance(IS_SWIMMING, IS_ALIVE, actionWeight, root.position, root.rotation, isHeadUnderWater, FRAME, _settings);
                PlaceIfShown();
            }
        }

        private float AlongTorso(CreatureBone bone)
        {
            Vector3 hips = Bone(CreatureBone.Hips).position;
            Vector3 torso = (Bone(CreatureBone.Neck).position - hips).normalized;

            return Vector3.Dot(Bone(bone).position - hips, torso);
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

        private PosePartMotion MotionOf(int phaseIndex, PosePart part)
        {
            Assert.That(_settings.Track, Is.Not.Null);
            Assert.That(_settings.Track.TryGetPhase(phaseIndex, out PoseTrackPhase phase), Is.True);

            foreach (PosePartMotion motion in phase.Parts)
            {
                if (motion.Part == part)
                    return motion;
            }

            Assert.Fail("The swimming track has no " + part + " in phase " + phaseIndex);

            return null;
        }
    }
}

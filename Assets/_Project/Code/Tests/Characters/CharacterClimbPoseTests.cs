using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class CharacterClimbPoseTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float FRAME = 1f / 60f;
        private const float WALL_DISTANCE = 0.4f;
        private const float POSITION_TOLERANCE = 0.0002f;
        private const float WALL_TOLERANCE = 0.12f;
        private const float STRIDE = 0.6f;
        private const float PLANT_SHARE = 0.7f;
        private const float SMALL_PATH_STEP = 0.01f;
        private const int FADE_FRAMES = 30;
        private const float PLANTED_PATH_SHARE = 0.1f;
        private const float JUST_BEFORE_WRAP = 0.00001f;
        private const float WRAP_TOLERANCE = 0.001f;

        private const float CLIMB_SPEED = 2f;
        private const int CYCLE_FRAMES = 90;
        private const int WALL_FACE_Z = 1;

        /// <summary>Насколько свисающая стопа отстоит от плоскости стены: не стоит на ней.</summary>
        private const float HANGING_GAP = 0.15f;

        private static readonly CreatureBone[] _feet = { CreatureBone.LeftFoot, CreatureBone.RightFoot };

        /// <summary>Сколько от кости головы до стены нужно, чтобы лицо в неё не уходило: полголовы и запас.</summary>
        private const float HEAD_CLEARANCE = 0.2f;

        /// <summary>Корень вплотную к обеим стенам вогнутого угла: бок и перед тела касаются их.</summary>
        private const float IN_THE_CORNER = 0.6f;

        private const int SIDE_WALL_X = 1;

        /// <summary>Курс в диагональ угла: так его доворачивает симуляция вплотную к боковой стене.</summary>
        private const float CORNER_DIAGONAL_DEGREES = 45f;

        private const float TURN_ON_THE_SPOT_DEGREES = 30f;

        private static readonly MovementBody Shape = new MovementBody
        {
            Radius = WALL_DISTANCE,
            Height = MovementTestWorld.CHARACTER_HEIGHT
        };

        private static readonly CreatureBone[] _hands = { CreatureBone.LeftHand, CreatureBone.RightHand };

        private static readonly CreatureBone[] _limbs =
        {
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private GameObject _root;
        private CreatureRigView _rig;
        private CharacterAnimationSettings _animation;
        private CharacterClimbPoseSettings _settings;
        private CharacterClimbPose _pose;
        private CharacterProportions _body;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Character climb pose test");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            _animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);

            Assert.IsNotNull(model, MODEL_PATH);
            Assert.IsNotNull(definition, RIG_PATH);
            Assert.IsNotNull(_animation, ANIMATION_PATH);

            Object.Instantiate(model, _root.transform, false);
            _rig = _root.AddComponent<CreatureRigView>();
            _rig.Bind(definition);
            _body = CharacterProportions.Of(_rig, 1f, _animation);
            _settings = new CharacterClimbPoseSettings();
            _settings.WithTrackForAuthoring(_animation.Body.ClimbPose.Track);
            Assert.IsNotNull(_settings.Track);
            _pose = new CharacterClimbPose();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null)
                Object.DestroyImmediate(_root);
        }

        [Test]
        public void PlantedLimb_StaysPutOnTheWallWhileTheBodyClimbs()
        {
            float path = STRIDE * PLANTED_PATH_SHARE;
            float before = path + ClimbLimbCycle.HeightOffset(path, 0f, STRIDE, PLANT_SHARE);
            float laterPath = path + SMALL_PATH_STEP;
            float after = laterPath + ClimbLimbCycle.HeightOffset(laterPath, 0f, STRIDE, PLANT_SHARE);

            Assert.That(after, Is.EqualTo(before).Within(POSITION_TOLERANCE), "стоящая конечность не едет по стене");
        }

        [Test]
        public void LimbCycle_HasNoJumpWhereItWrapsAround()
        {
            float endOfCycle = ClimbLimbCycle.HeightOffset(STRIDE - JUST_BEFORE_WRAP, 0f, STRIDE, PLANT_SHARE);
            float startOfCycle = ClimbLimbCycle.HeightOffset(STRIDE, 0f, STRIDE, PLANT_SHARE);

            Assert.That(endOfCycle, Is.EqualTo(startOfCycle).Within(WRAP_TOLERANCE));
        }

        [Test]
        public void ClimbingPose_PutsHandsAndFeetAgainstTheWall()
        {
            ClimbState climb = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };

            SettlePose(climb);

            float wallZ = _root.transform.position.z + WALL_DISTANCE;

            foreach (CreatureBone limb in _limbs)
            {
                float distanceToWall = wallZ - _rig.BoneOf(limb).position.z;

                Assert.That(distanceToWall, Is.InRange(-WALL_TOLERANCE, WALL_TOLERANCE), $"{limb} не у стены");
            }

            float leftHandHeight = _rig.BoneOf(CreatureBone.LeftHand).position.y;
            Assert.That(leftHandHeight, Is.GreaterThan(_body.ShoulderHeight), "кисти тянутся вверх по стене");
        }

        [Test]
        public void WholeClimbCycle_KeepsHandsOnTheWallAndTheHeadOffIt()
        {
            ClimbState climb = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };
            SettlePose(climb);
            float wallZ = _root.transform.position.z + WALL_DISTANCE;
            float climbStep = CLIMB_SPEED * FRAME;

            for (int frame = 0; frame < CYCLE_FRAMES; frame++)
            {
                _root.transform.position += Vector3.up * climbStep;
                RigRest.Place(_rig);
                _pose.Advance(climb, _root.transform.position, _root.transform.rotation, FRAME, _settings);
                PlaceIfShown(null);

                foreach (CreatureBone hand in _hands)
                {
                    float handGap = wallZ - _rig.BoneOf(hand).position.z;
                    Assert.That(handGap, Is.InRange(-WALL_TOLERANCE, WALL_TOLERANCE), $"кадр {frame}: {hand} отлип от стены");
                }

                float headGap = wallZ - _rig.BoneOf(CreatureBone.Head).position.z;
                Assert.That(headGap, Is.GreaterThan(HEAD_CLEARANCE), $"кадр {frame}: голова в стене");
            }
        }

        [Test]
        public void HandAboveAShortWall_GripsItsTopEdgeInsteadOfTheAir()
        {
            using MovementTestWorld world = new MovementTestWorld();
            int wallTop = MovementTestWorld.FLAT_SURFACE_HEIGHT + 2;
            world.PlaceBlocksInBox(new int3(-2, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, WALL_FACE_Z), new int3(2, wallTop - 1, WALL_FACE_Z + 2), BlockType.Stone);
            _root.transform.position = new Vector3(0.5f, MovementTestWorld.GROUND_HEIGHT, WALL_FACE_Z - WALL_DISTANCE);

            SettlePose(Climbing(), world);

            foreach (CreatureBone hand in _hands)
                Assert.That(_rig.BoneOf(hand).position.y, Is.LessThanOrEqualTo(wallTop + POSITION_TOLERANCE), $"{hand} выше края стены");
        }

        [Test]
        public void FootWithNoWallBehindIt_HangsInsteadOfStandingOnAir()
        {
            using MovementTestWorld world = new MovementTestWorld();
            int lipBottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 2;
            world.PlaceBlocksInBox(new int3(-2, lipBottom, WALL_FACE_Z), new int3(2, lipBottom + 3, WALL_FACE_Z + 2), BlockType.Stone);
            _root.transform.position = new Vector3(0.5f, MovementTestWorld.GROUND_HEIGHT, WALL_FACE_Z - WALL_DISTANCE);

            SettlePose(Climbing(), world);

            foreach (CreatureBone foot in _feet)
            {
                Vector3 position = _rig.BoneOf(foot).position;

                Assert.That(position.y, Is.LessThan(lipBottom), $"{foot} не ниже кромки");
                Assert.That(WALL_FACE_Z - position.z, Is.GreaterThan(HANGING_GAP), $"{foot} упирается в воздух у стены");
            }
        }

        [Test]
        public void InAnInnerCorner_EachHandTakesTheWallInFrontOfIt()
        {
            using MovementTestWorld world = new MovementTestWorld();
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + 3;
            world.PlaceBlocksInBox(new int3(-3, bottom, WALL_FACE_Z), new int3(3, top, WALL_FACE_Z + 2), BlockType.Stone);
            world.PlaceBlocksInBox(new int3(SIDE_WALL_X, bottom, WALL_FACE_Z - 3), new int3(SIDE_WALL_X + 2, top, WALL_FACE_Z - 1), BlockType.Stone);
            _root.transform.SetPositionAndRotation(
                new Vector3(IN_THE_CORNER, MovementTestWorld.GROUND_HEIGHT, IN_THE_CORNER),
                Quaternion.Euler(0f, CORNER_DIAGONAL_DEGREES, 0f)
            );

            SettlePose(Climbing(), world);

            Vector3 rightHand = _rig.BoneOf(CreatureBone.RightHand).position;
            Vector3 leftHand = _rig.BoneOf(CreatureBone.LeftHand).position;
            Assert.That(SIDE_WALL_X - rightHand.x, Is.InRange(-WALL_TOLERANCE, WALL_TOLERANCE), "правая кисть на боковой стене");
            Assert.That(WALL_FACE_Z - rightHand.z, Is.GreaterThan(WALL_TOLERANCE), "и не на основной");
            Assert.That(WALL_FACE_Z - leftHand.z, Is.InRange(-WALL_TOLERANCE, WALL_TOLERANCE), "левая кисть на основной стене");
        }

        [Test]
        public void PlantedHand_StaysPutWhileTheBodyTurns()
        {
            using MovementTestWorld world = new MovementTestWorld();
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            world.PlaceBlocksInBox(new int3(-3, bottom, WALL_FACE_Z), new int3(3, bottom + 3, WALL_FACE_Z + 2), BlockType.Stone);
            _root.transform.position = new Vector3(0.5f, MovementTestWorld.GROUND_HEIGHT, WALL_FACE_Z - WALL_DISTANCE);
            SettlePose(Climbing(), world);
            Vector3 leftHandBefore = _rig.BoneOf(CreatureBone.LeftHand).position;

            _root.transform.rotation = Quaternion.Euler(0f, TURN_ON_THE_SPOT_DEGREES, 0f);
            SettlePose(Climbing(), world);

            Vector3 leftHandAfter = _rig.BoneOf(CreatureBone.LeftHand).position;
            Assert.That(Vector3.Distance(leftHandAfter, leftHandBefore), Is.LessThan(WALL_TOLERANCE), "стоящая кисть не едет вместе с поворотом тела");
        }

        [Test]
        public void ReleasedPose_ReturnsEveryLimbToTheOrdinaryPose()
        {
            Vector3[] ordinary = LimbPositions();
            ClimbState climb = new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };
            SettlePose(climb);

            SettlePose(default(ClimbState));

            Vector3[] released = LimbPositions();

            for (int index = 0; index < _limbs.Length; index++)
                Assert.That(Vector3.Distance(released[index], ordinary[index]), Is.LessThan(POSITION_TOLERANCE), _limbs[index].ToString());
        }

        private void PlaceIfShown(IWorld world)
        {
            if (_pose.IsShown)
                _pose.PlaceOver(_rig, _body, Shape, _settings, world);
        }

        private void SettlePose(ClimbState climb, IWorld world = null)
        {
            for (int frame = 0; frame < FADE_FRAMES; frame++)
            {
                RigRest.Place(_rig);
                _pose.Advance(climb, _root.transform.position, _root.transform.rotation, FRAME, _settings);
                PlaceIfShown(world);
            }
        }

        private static ClimbState Climbing()
        {
            return new ClimbState { Mode = ClimbMode.Climbing, Wall = ClimbWallSide.PositiveZ };
        }

        private Vector3[] LimbPositions()
        {
            Vector3[] positions = new Vector3[_limbs.Length];

            for (int index = 0; index < _limbs.Length; index++)
                positions[index] = _rig.BoneOf(_limbs[index]).position;

            return positions;
        }
    }
}

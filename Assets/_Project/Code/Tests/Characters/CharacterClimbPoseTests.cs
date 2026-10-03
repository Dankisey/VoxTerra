using _Project.Code.Client.Presentation.Characters;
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
    /// <summary>Поза на стене: кисти и стопы у стены, конечность стоит на опоре, слой снимается без следа.</summary>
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

        /// <summary>С какого расстояния до боковой стены угла за неё берутся: как в настройках лазания по умолчанию.</summary>
        private const float CORNER_REACH = 0.8f;

        /// <summary>Где поставить корень, чтобы бок тела был у боковой стены угла в 0.1 м.</summary>
        private const float NEAR_SIDE_WALL_X = 0.5f;

        private const int SIDE_WALL_X = 1;

        /// <summary>Насколько кисть на боковой стене должна отступить от основной.</summary>
        private const float CORNER_BACK = 0.1f;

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
                _pose.RestorePose(_rig);
                _pose.Advance(climb, _root.transform.position, FRAME, _settings);
                _pose.Apply(_rig, _body, Shape, _settings, null, CORNER_REACH);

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
            world.PlaceWall(new int3(-2, MovementTestWorld.FLAT_SURFACE_HEIGHT + 1, WALL_FACE_Z), new int3(2, wallTop - 1, WALL_FACE_Z + 2), BlockType.Stone);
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
            world.PlaceWall(new int3(-2, lipBottom, WALL_FACE_Z), new int3(2, lipBottom + 3, WALL_FACE_Z + 2), BlockType.Stone);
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
        public void NearAnInnerCorner_NearSideHandAlreadyTakesTheSideWall()
        {
            using MovementTestWorld world = new MovementTestWorld();
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            int top = bottom + 3;
            world.PlaceWall(new int3(-3, bottom, WALL_FACE_Z), new int3(3, top, WALL_FACE_Z + 2), BlockType.Stone);
            world.PlaceWall(new int3(SIDE_WALL_X, bottom, WALL_FACE_Z - 3), new int3(SIDE_WALL_X + 2, top, WALL_FACE_Z - 1), BlockType.Stone);
            _root.transform.position = new Vector3(NEAR_SIDE_WALL_X, MovementTestWorld.GROUND_HEIGHT, WALL_FACE_Z - WALL_DISTANCE);

            SettlePose(Climbing(), world);

            Vector3 rightHand = _rig.BoneOf(CreatureBone.RightHand).position;
            Vector3 leftHand = _rig.BoneOf(CreatureBone.LeftHand).position;
            Assert.That(SIDE_WALL_X - rightHand.x, Is.InRange(-WALL_TOLERANCE, WALL_TOLERANCE), "кисть со стороны угла на боковой стене");
            Assert.That(WALL_FACE_Z - rightHand.z, Is.GreaterThan(CORNER_BACK), "и отступила от основной стены");
            Assert.That(WALL_FACE_Z - leftHand.z, Is.InRange(-WALL_TOLERANCE, WALL_TOLERANCE), "дальняя кисть осталась на основной стене");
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

        private void SettlePose(ClimbState climb, IWorld world = null)
        {
            for (int frame = 0; frame < FADE_FRAMES; frame++)
            {
                _pose.RestorePose(_rig);
                _pose.Advance(climb, _root.transform.position, FRAME, _settings);
                _pose.Apply(_rig, _body, Shape, _settings, world, CORNER_REACH);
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

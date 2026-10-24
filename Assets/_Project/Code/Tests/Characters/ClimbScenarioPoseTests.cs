using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Climb;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class ClimbScenarioPoseTests
    {
        private const string MODEL_PATH = "Assets/_Project/Art/Rigs/CharacterRig.fbx";
        private const string RIG_PATH = "Assets/_Project/Settings/Characters/Rigs/CharacterRig.asset";
        private const string ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float FULL_STAMINA = 100f;
        private const int WALL_Z = 2;
        private const int WALL_HALF_WIDTH = 4;
        private const int WALL_DEPTH = 40;
        private const int WALL_HEIGHT = 25;
        private const int OVERHANG_HEIGHT = 4;
        private const int SIDE_WALL_X = 2;
        private const int RUN_TICKS = 150;
        private const int FRAMES_PER_TICK = 2;
        private const int CLIMB_UP_TICKS = 40;
        private const int SIDEWAYS_TICKS = 60;
        private const int TAPPED_TICKS = 360;
        private const int TAP_PERIOD_TICKS = 4;
        private const int SETTLE_TICKS = 10;
        private const int HANG_TICKS = 30;

        private const float DEEP_TILT = 0.8f;
        private const int SEARCH_BLOCKS = 2;

        private const float MAX_HAND_GAP = 0.35f;

        private const float MIN_FEET_APART = 0.2f;

        private const float STILL_STEP = 0.005f;

        private const float MIN_STILL_SHARE = 0.6f;

        private readonly float2 _forward = new float2(0f, 1f);
        private readonly float2 _backward = new float2(0f, -1f);
        private readonly float2 _sideways = new float2(1f, 0f);

        private readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips, CreatureBone.Spine, CreatureBone.Chest, CreatureBone.Head,
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private readonly CreatureBone[] _hands = { CreatureBone.LeftHand, CreatureBone.RightHand };

        private readonly CreatureBone[] _limbs =
        {
            CreatureBone.LeftHand, CreatureBone.RightHand, CreatureBone.LeftFoot, CreatureBone.RightFoot
        };

        private GameObject _root;
        private CreatureRigView _rig;
        private CharacterProportions _body;
        private CharacterClimbPoseSettings _poseSettings;
        private CharacterClimbPose _pose;
        private MovementTestWorld _world;
        private ClimbSettings _climb;
        private MovementBody _shape;
        private uint _tick;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly RigRest _rigRest;
        private readonly FootReach _footReach;
        private readonly PosePartGeometryFactory _posePartGeometryFactory;
        private readonly WallLimbReach _wallLimbReach;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public ClimbScenarioPoseTests()
        {
            _footReach = _testComposition.Get<FootReach>();
            _posePartGeometryFactory = _testComposition.Get<PosePartGeometryFactory>();
            _wallLimbReach = _testComposition.Get<WallLimbReach>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
            _rigRest = _testComposition.Get<RigRest>();
        }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Climb scenario pose test");
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_PATH);
            CreatureRigDefinition definition = AssetDatabase.LoadAssetAtPath<CreatureRigDefinition>(RIG_PATH);
            CharacterAnimationSettings animation = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(ANIMATION_PATH);
            Object.Instantiate(model, _root.transform, false);
            _rig = _testComposition.AddComponent<CreatureRigView>(_root);
            _rig.Bind(definition);
            _body = _characterProportionCalculator.Of(_rig, 1f, animation);
            _poseSettings = new CharacterClimbPoseSettings();
            _poseSettings.WithTrackForAuthoring(animation.Body.ClimbPose.Track);
            Assert.IsNotNull(_poseSettings.Track);
            _pose = new CharacterClimbPose(
                climbHoldBlenderDependency: _testComposition.Get<ClimbHoldBlender>(),
                climbHoldFinderDependency: _testComposition.Get<ClimbHoldFinder>(),
                climbHoldSeparatorDependency: _testComposition.Get<ClimbHoldSeparator>(),
                climbLimbCycleDependency: _testComposition.Get<ClimbLimbCycle>(),
                climbPoseBonesDependency: _testComposition.Get<ClimbPoseBones>(),
                climbPoseProgressDependency: _testComposition.Get<ClimbPoseProgress>(),
                climbTrackPhaseReaderDependency: _testComposition.Get<ClimbTrackPhaseReader>(),
                climbTransitionDependency: _testComposition.Get<ClimbTransition>(),
                movementStepDependency: _testComposition.Get<MovementStep>(),
                overhangClearanceDependency: _testComposition.Get<OverhangClearance>(),
                poseTrackSamplerDependency: _testComposition.Get<PoseTrackSampler>(),
                wallFinderDependency: _testComposition.Get<WallFinder>(),
                wallGripDependency: _testComposition.Get<WallGrip>(),
                footReachDependency: _footReach,
                posePartGeometryFactoryDependency: _posePartGeometryFactory,
                wallLimbReachDependency: _wallLimbReach
            );

            _world = new MovementTestWorld();
            _climb = ScriptableObject.CreateInstance<ClimbSettings>();
            _world.MovementSettings.ApplyClimbForAuthoring(_climb);
            _shape = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
            _tick = 100u;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            _world.Dispose();
            Object.DestroyImmediate(_climb);
        }

        [Test]
        public void DeepOverhang_KeepsEveryNumberFinite()
        {
            PlaceBlocksInBox();
            PlaceOverhang(2);

            RunAndAssertFinite(_forward, RUN_TICKS);
        }

        [Test]
        public void OneBlockOverhangUpAndDown_KeepsEveryNumberFinite()
        {
            PlaceBlocksInBox();
            PlaceOverhang(1);
            PlayerSimulationState state = RunAndAssertFinite(_forward, RUN_TICKS / 2);

            RunAndAssertFinite(state, _backward, RUN_TICKS / 2);
        }

        [Test]
        public void BothCorners_KeepEveryNumberFinite()
        {
            PlaceBothCorners();
            PlayerSimulationState state = RunAndAssertFinite(_forward, RUN_TICKS / 4);

            state = RunAndAssertFinite(state, _sideways, RUN_TICKS);
            RunAndAssertFinite(state, -_sideways, RUN_TICKS * 2);
        }

        [Test]
        public void DeepOverhangTilt_HandsHoldTheLipHeadStaysOutAndLimbsStayStill()
        {
            PlaceBlocksInBox();
            PlaceOverhang(2);
            float headSize = CharacterRigConstants.RIG_HEIGHT - _rig.RestPositionOf(CreatureBone.Head).y;
            PlayerSimulationState state = RunAndAssertFinite(_forward, 1);

            for (int index = 0; index < RUN_TICKS && state.Climb.Mode != ClimbMode.Slipping; index++)
                state = RunAndAssertFinite(state, _forward, 1);

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Slipping));

            for (int index = 0; state.Climb.TransitionProgress < DEEP_TILT && index < RUN_TICKS; index++)
            {
                bool isPressed = index % TAP_PERIOD_TICKS == 0;
                state = RunAndAssertFinite(state, isPressed ? _forward : float2.zero, 1);
                Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Slipping), "slipped before required slope");
                AssertHeadOutOfBlocks(headSize, index);
            }

            state = RunAndAssertFinite(state, float2.zero, SETTLE_TICKS);
            Vector3[] before = LimbPositions();

            for (int index = 0; index < HANG_TICKS; index++)
            {
                state = RunAndAssertFinite(state, float2.zero, 1);
                Vector3[] now = LimbPositions();

                for (int limb = 0; limb < _limbs.Length; limb++)
                    Assert.That(Vector3.Distance(now[limb], before[limb]), Is.LessThan(STILL_STEP), $"tick {index}: {_limbs[limb]} jerks");

                AssertHeadOutOfBlocks(headSize, index);

                before = now;
            }

            foreach (CreatureBone hand in _hands)
                Assert.That(DistanceToNearestBlock(_rig.BoneOf(hand).position), Is.LessThan(MAX_HAND_GAP), $"{hand} does not hold ledge");
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void CornersWithTappedInput_HandsAlwaysHoldBlocksAndFeetNeverMeet(float direction)
        {
            PlaceBothCorners();
            PlayerSimulationState state = RunAndAssertFinite(_forward, CLIMB_UP_TICKS);

            for (int index = 0; index < TAPPED_TICKS; index++)
            {
                bool isPressed = index % TAP_PERIOD_TICKS == 0;
                state = RunAndAssertFinite(state, isPressed ? _sideways * direction : float2.zero, 1);

                if (state.Climb.Mode == ClimbMode.None)
                    continue;

                foreach (CreatureBone hand in _hands)
                {
                    float gap = DistanceToNearestBlock(_rig.BoneOf(hand).position);
                    Assert.That(gap, Is.LessThan(MAX_HAND_GAP), $"tick {index}: {hand} in air, {state.Climb.Mode}");
                }

                float feetApart = Vector3.Distance(_rig.BoneOf(CreatureBone.LeftFoot).position, _rig.BoneOf(CreatureBone.RightFoot).position);
                Assert.That(feetApart, Is.GreaterThan(MIN_FEET_APART), $"tick {index}: feet came together, {state.Climb.Mode}");
            }
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ClimbingSideways_FeetNeverSwapSidesAndStandStill(float direction)
        {
            PlaceBlocksInBox();
            PlayerSimulationState state = RunAndAssertFinite(_forward, CLIMB_UP_TICKS);
            int frames = 0;
            int swappedFrames = 0;
            int stillFeetFrames = 0;
            Vector3 lastLeftFoot = _rig.BoneOf(CreatureBone.LeftFoot).position;

            for (int index = 0; index < SIDEWAYS_TICKS; index++)
            {
                state = RunAndAssertFinite(state, _sideways * direction, 1);
                Vector3 right = _root.transform.right;
                Vector3 leftFoot = _rig.BoneOf(CreatureBone.LeftFoot).position;
                Vector3 rightFoot = _rig.BoneOf(CreatureBone.RightFoot).position;
                bool isSwapped = Vector3.Dot(rightFoot - leftFoot, right) < 0f;
                bool isStill = Vector3.Distance(leftFoot, lastLeftFoot) < STILL_STEP;

                frames++;
                swappedFrames += isSwapped ? 1 : 0;
                stillFeetFrames += isStill ? 1 : 0;
                lastLeftFoot = leftFoot;
            }

            Assert.That(state.Climb.Mode, Is.EqualTo(ClimbMode.Climbing));
            Assert.That(swappedFrames, Is.Zero, "feet crossed each other");
            Assert.That(stillFeetFrames / (float)frames, Is.GreaterThan(MIN_STILL_SHARE), "foot slides with body");
        }

        private PlayerSimulationState RunAndAssertFinite(float2 moveAxis, int ticks)
        {
            PlayerSimulationState standing = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                },
                Stamina = { Current = FULL_STAMINA },
            };

            return RunAndAssertFinite(standing, moveAxis, ticks);
        }

        private PlayerSimulationState RunAndAssertFinite(PlayerSimulationState state, float2 moveAxis, int ticks)
        {
            for (int index = 0; index < ticks; index++)
            {
                _tick++;
                InputCommand input = new InputCommand(_tick, moveAxis, 0f, 0f, true);
                state = _playerSimulationStep.Execute(state, input, _shape, _world, _world.MovementSettings, new PlayerCombatContent(new DodgeDefinition()));

                Assert.That(IsFinite(state.Movement.Position), Is.True, $"tick {index}: root {state.Movement.Position}, {state.Climb.Mode}");

                _root.transform.SetPositionAndRotation(state.Movement.Position, state.Movement.Rotation);

                for (int frame = 0; frame < FRAMES_PER_TICK; frame++)
                {
                    _rigRest.Place(_rig);
                    _pose.Advance(state.Climb, _root.transform.position, _root.transform.rotation, SimulationTimeFrame(), _poseSettings);
                    PlaceIfShown();

                    foreach (CreatureBone bone in _bones)
                    {
                        Vector3 position = _rig.BoneOf(bone).position;
                        Assert.That(IsFinite(position), Is.True, $"tick {index}: {bone} = {position}, {state.Climb.Mode}");
                    }
                }
            }

            return state;
        }

        private void PlaceBlocksInBox()
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, bottom, WALL_Z), new int3(WALL_HALF_WIDTH, bottom + WALL_HEIGHT, WALL_Z + WALL_DEPTH), BlockType.Stone);
        }

        private void PlaceOverhang(int depth)
        {
            int layer = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1 + OVERHANG_HEIGHT;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, layer, WALL_Z - depth), new int3(WALL_HALF_WIDTH, layer, WALL_Z - 1), BlockType.Stone);
        }

        private void PlaceIfShown()
        {
            if (_pose.IsShown)
                _pose.PlaceOver(_rig, _body, _shape, _poseSettings, _world);
        }

        private float SimulationTimeFrame()
        {
            return 1f / 60f;
        }

        private void AssertHeadOutOfBlocks(float headSize, int tick)
        {
            Transform head = _rig.BoneOf(CreatureBone.Head);
            Vector3 headUp = head.rotation * Quaternion.Inverse(_rig.RestRotationOf(CreatureBone.Head)) * Vector3.up;
            Vector3 headTop = head.position + headUp * headSize;
            bool isInside = _world.IsSolid((int3)math.floor((float3)headTop));

            Assert.That(isInside, Is.False, $"tick {tick}: head in block at {headTop}");
        }

        private Vector3[] LimbPositions()
        {
            Vector3[] positions = new Vector3[_limbs.Length];

            for (int limb = 0; limb < _limbs.Length; limb++)
                positions[limb] = _rig.BoneOf(_limbs[limb]).position;

            return positions;
        }

        private void PlaceBothCorners()
        {
            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH, bottom, WALL_Z), new int3(SIDE_WALL_X - 1, bottom + WALL_HEIGHT, WALL_Z + WALL_DEPTH), BlockType.Stone);
            _world.PlaceBlocksInBox(new int3(-WALL_HALF_WIDTH - 4, bottom, -WALL_HALF_WIDTH), new int3(-WALL_HALF_WIDTH - 1, bottom + WALL_HEIGHT, WALL_Z - 1), BlockType.Stone);
        }

        private float DistanceToNearestBlock(Vector3 point)
        {
            int3 center = (int3)math.floor((float3)point);
            float nearest = float.MaxValue;

            for (int x = -SEARCH_BLOCKS; x <= SEARCH_BLOCKS; x++)
            {
                for (int y = -SEARCH_BLOCKS; y <= SEARCH_BLOCKS; y++)
                {
                    for (int z = -SEARCH_BLOCKS; z <= SEARCH_BLOCKS; z++)
                    {
                        int3 cell = center + new int3(x, y, z);

                        if (_world.IsSolid(cell) == false)
                            continue;

                        float3 closest = math.clamp((float3)point, cell, cell + 1);
                        nearest = math.min(nearest, math.distance(closest, (float3)point));
                    }
                }
            }

            return nearest;
        }

        private bool IsFinite(Vector3 value)
        {
            return float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
        }

        private bool IsFinite(float3 value)
        {
            return math.all(math.isfinite(value));
        }
    }
}

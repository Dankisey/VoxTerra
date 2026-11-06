using _Project.Code.Client.Presentation.Characters.Humanoids;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    // Real human assets on the pose stand, driven by the shared player simulation step.
    [TestFixture]
    public sealed class HumanoidGaitStandTests
    {
        private const bool IS_RUNNING = true;
        private const bool IS_WALKING = false;
        private const int SETTLE_FRAMES = 120;
        private const int MEASURED_FRAMES = 300;
        private const int TURN_START_TICK = 30;
        private const float TICKS_PER_SECOND = 30f;
        private const float MAX_PLANTED_SIDEWAYS = 0.66f;
        private const float MAX_SWINGING_SIDEWAYS = 0.8f;
        private const int LEDGE_HEIGHT = 3;
        private const int WALKING_LEDGE_Z = 14;
        private const int RUNNING_LEDGE_Z = 26;
        private const int LEDGE_HALF_WIDTH = 8;
        private const int FRAMES_BEFORE_RUN_UP_ENDS = 60;
        private const int HELD_STRIDE_FRAMES = 12;
        private const float MIN_HELD_STRIDE = 0.5f;
        private const int GATHERED_FRAMES = 30;
        private const float MAX_TRAILING_FOOT = 0.15f;
        private const float START_HEIGHT = 0.5f;
        private const int SHARP_TURN_FRAME = 60;
        private const int ZIGZAG_START_FRAME = 40;
        private const int ZIGZAG_LEG_FRAMES = 20;
        private const int SHARP_TURN_MEASURED_FRAMES = 195;
        private const float TURNED_AWAY_DEGREES = 60f;
        private const int MOST_TURNED_AWAY_FRAMES_AFTER_A_REVERSAL = 4;
        private const float MAX_SIDEWAYS_AFTER_A_QUARTER_TURN = 0.4f;
        private const float SHORTEST_ZIGZAG_STRIDE = 0.6f;
        private const int MOST_ZIGZAG_STEPS = 13;
        private const int FALL_LEDGE_HEIGHT = 8;
        private const int DEEP_FALL_FRAMES = 30;
        private const float MIN_FALL_HAND_RISE = 0.05f;
        private const float MIN_FALL_HAND_AHEAD = 0.1f;
        private const float MAX_FALL_SHOULDER_TILT = 0.06f;
        private const float MIN_FALL_HEAD_PITCH_DEGREES = 12f;
        private const float MAX_FALL_FINGER_RISE_DEGREES = 30f;
        private const float MIN_FALL_PALM_FORWARD = 0.7f;
        private const float MIN_JUMP_ARM_RISE = 0.3f;
        private const int JUMP_FRAME = 30;
        private const float LEFT = -1f;
        private const float RIGHT = 1f;
        private const float HALF = 0.5f;
        private const int STEP_Z = 6;
        private const int STEP_FRAMES = 120;
        private const float MIN_STEP_UP_LEAN_DEGREES = 8f;
        private const float FULL_STAMINA = 100f;
        private const float SWIM_SPEED_SHARE = 0.8f;
        private const float MAX_STRAFE_FEET_CENTER_OFFSET = 0.6f;
        private const int MOST_STRAFE_FRAMES_WITHOUT_SUPPORT = 0;

        private readonly float2 _forward = new float2(0f, 1f);
        private readonly float2 _back = new float2(0f, -1f);
        private readonly float2 _right = new float2(1f, 0f);
        private readonly float2 _forwardRight = math.normalize(new float2(1f, 1f));
        private readonly float2 _forwardLeft = math.normalize(new float2(-1f, 1f));
        private readonly PlayerSimulationStep _playerSimulationStep = new AuthoringComposition().Get<PlayerSimulationStep>();
        private readonly MovementBody _shape = new MovementBody
        {
            Radius = MovementTestWorld.CHARACTER_RADIUS,
            Height = MovementTestWorld.CHARACTER_HEIGHT,
            Speed = 4f,
            JumpSpeed = 9f,
            StepHeight = 1f,
        };

        [TestCase(IS_WALKING, 45f)]
        [TestCase(IS_WALKING, 90f)]
        [TestCase(IS_WALKING, 180f)]
        [TestCase(IS_RUNNING, 45f)]
        [TestCase(IS_RUNNING, 90f)]
        [TestCase(IS_RUNNING, 180f)]
        public void TurningWhileMoving_KeepsTheFeetOnTheirSideOfTheBody(bool isRunning, float degreesPerSecond)
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), isRunning, this);
                float turnPerTick = math.radians(degreesPerSecond) / TICKS_PER_SECOND;
                float widestPlanted = 0f;
                float widestSwinging = 0f;

                for (int frame = 0; frame < SETTLE_FRAMES + MEASURED_FRAMES; frame++)
                {
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, tick > TURN_START_TICK ? turnPerTick : 0f, ref input), null);

                    if (frame < SETTLE_FRAMES)
                        continue;

                    FootPlacement feet = stand.Pose.Feet;
                    float leftSideways = SidewaysOf(feet.LeftFoot, stand);
                    float rightSideways = SidewaysOf(feet.RightFoot, stand);
                    widestPlanted = math.max(widestPlanted, feet.IsLeftPlanted ? leftSideways : 0f);
                    widestPlanted = math.max(widestPlanted, feet.IsRightPlanted ? rightSideways : 0f);
                    widestSwinging = math.max(widestSwinging, feet.IsLeftPlanted ? 0f : leftSideways);
                    widestSwinging = math.max(widestSwinging, feet.IsRightPlanted ? 0f : rightSideways);
                }

                Assert.That(widestPlanted, Is.LessThanOrEqualTo(MAX_PLANTED_SIDEWAYS), "planted foot drifted out of the turn");
                Assert.That(widestSwinging, Is.LessThanOrEqualTo(MAX_SWINGING_SIDEWAYS), "swinging foot flew out of the turn");
            }
        }

        [TestCase(IS_WALKING)]
        [TestCase(IS_RUNNING)]
        public void RunningOffALedge_KeepsTheStrideAndThenGathersTheFeetUnderTheHips(bool isRunning)
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                int ground = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
                int ledgeZ = isRunning ? RUNNING_LEDGE_Z : WALKING_LEDGE_Z;
                world.PlaceBlocksInBox(
                    new int3(-LEDGE_HALF_WIDTH, ground, -LEDGE_HALF_WIDTH),
                    new int3(LEDGE_HALF_WIDTH, ground + LEDGE_HEIGHT - 1, ledgeZ),
                    BlockType.Stone
                );
                SimulatedRunner runner = new SimulatedRunner(world, new float3(START_HEIGHT, ground + LEDGE_HEIGHT, START_HEIGHT), isRunning, this);
                int airborneFrames = -1;
                float heldStride = 0f;
                float trailingFoot = 0f;

                for (int frame = 0; airborneFrames <= GATHERED_FRAMES; frame++)
                {
                    Assert.That(frame, Is.LessThan(SETTLE_FRAMES * 4), "the body never left the ledge");
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, ref input), null);

                    bool hasLeftTheLedge = runner.IsGrounded == false && frame > FRAMES_BEFORE_RUN_UP_ENDS;

                    if (airborneFrames < 0 && hasLeftTheLedge == false)
                        continue;

                    airborneFrames++;
                    FootPlacement feet = stand.Pose.Feet;
                    float leftAhead = AheadOf(feet.LeftFoot, stand);
                    float rightAhead = AheadOf(feet.RightFoot, stand);

                    if (airborneFrames == HELD_STRIDE_FRAMES)
                        heldStride = math.abs(leftAhead - rightAhead);

                    if (airborneFrames == GATHERED_FRAMES)
                        trailingFoot = -math.min(leftAhead, rightAhead);
                }

                Assert.That(heldStride, Is.GreaterThanOrEqualTo(MIN_HELD_STRIDE), "feet collapsed together right after takeoff");
                Assert.That(trailingFoot, Is.LessThanOrEqualTo(MAX_TRAILING_FOOT), "feet trail behind the hips instead of gathering under them");
            }
        }

        [Test]
        public void StrafingInCombatMode_KeepsTheFeetUnderTheBodyFacingItsHeading()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), IS_WALKING, this);
                runner.HoldCombatMode();
                int turnedAwayFrames = 0;
                int framesWithoutSupport = 0;
                float widestCenterOffset = 0f;

                for (int frame = 0; frame < SETTLE_FRAMES + MEASURED_FRAMES; frame++)
                {
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, _right, ref input), null);

                    if (frame < SETTLE_FRAMES)
                        continue;

                    FootPlacement feet = stand.Pose.Feet;
                    float bodyYaw = YawOf(stand);
                    float3 feetCenter = (feet.LeftFoot + feet.RightFoot) * HALF;
                    bool hasNoSupport = feet.IsLeftPlanted == false && feet.IsRightPlanted == false;
                    turnedAwayFrames += IsPlantedAndTurnedAway(feet.IsLeftPlanted, feet.LeftYaw, bodyYaw) ? 1 : 0;
                    turnedAwayFrames += IsPlantedAndTurnedAway(feet.IsRightPlanted, feet.RightYaw, bodyYaw) ? 1 : 0;
                    framesWithoutSupport += hasNoSupport ? 1 : 0;
                    widestCenterOffset = math.max(widestCenterOffset, HorizontalDistanceOf(feetCenter, stand.RigTransform.position));
                }

                Assert.That(turnedAwayFrames, Is.Zero, "planted feet turned toward the travel instead of the body heading");
                Assert.That(widestCenterOffset, Is.LessThanOrEqualTo(MAX_STRAFE_FEET_CENTER_OFFSET), "both feet went off to one side of the body");
                Assert.That(framesWithoutSupport, Is.LessThanOrEqualTo(MOST_STRAFE_FRAMES_WITHOUT_SUPPORT), "both feet swung together");
            }
        }

        [Test]
        public void ReversingWhileWalking_TurnsThePlantedFeetAroundQuickly()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), IS_WALKING, this);
                int turnedAwayFrames = 0;

                for (int frame = 0; frame < SHARP_TURN_FRAME + SHARP_TURN_MEASURED_FRAMES; frame++)
                {
                    float2 moveAxis = frame > SHARP_TURN_FRAME ? _back : _forward;
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, moveAxis, ref input), null);
                    FootPlacement feet = stand.Pose.Feet;
                    float bodyYaw = YawOf(stand);
                    turnedAwayFrames += IsPlantedAndTurnedAway(feet.IsLeftPlanted, feet.LeftYaw, bodyYaw) ? 1 : 0;
                    turnedAwayFrames += IsPlantedAndTurnedAway(feet.IsRightPlanted, feet.RightYaw, bodyYaw) ? 1 : 0;
                }

                Assert.That(turnedAwayFrames, Is.LessThanOrEqualTo(MOST_TURNED_AWAY_FRAMES_AFTER_A_REVERSAL), "planted feet kept facing the old way");
            }
        }

        [Test]
        public void QuarterTurnWhileWalking_KeepsTheFeetBesideTheBody()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), IS_WALKING, this);
                float widest = 0f;

                for (int frame = 0; frame < SHARP_TURN_FRAME + SHARP_TURN_MEASURED_FRAMES; frame++)
                {
                    float2 moveAxis = frame > SHARP_TURN_FRAME ? _right : _forward;
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, moveAxis, ref input), null);
                    FootPlacement feet = stand.Pose.Feet;
                    widest = math.max(widest, math.max(SidewaysOf(feet.LeftFoot, stand), SidewaysOf(feet.RightFoot, stand)));
                }

                Assert.That(widest, Is.LessThanOrEqualTo(MAX_SIDEWAYS_AFTER_A_QUARTER_TURN), "a foot was flung sideways by the turn");
            }
        }

        [Test]
        public void ZigzagWhileWalking_TakesNoShortExtraSteps()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), IS_WALKING, this);
                StrideCounter left = new StrideCounter();
                StrideCounter right = new StrideCounter();

                for (int frame = 0; frame < SHARP_TURN_FRAME + SHARP_TURN_MEASURED_FRAMES; frame++)
                {
                    bool isRightLeg = (frame / ZIGZAG_LEG_FRAMES) % 2 == 0;
                    float2 zigzag = isRightLeg ? _forwardRight : _forwardLeft;
                    float2 moveAxis = frame > ZIGZAG_START_FRAME ? zigzag : _forward;
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, moveAxis, ref input), null);

                    if (frame < SHARP_TURN_FRAME)
                        continue;

                    FootPlacement feet = stand.Pose.Feet;
                    left.Track(feet.IsLeftPlanted, feet.LeftFoot);
                    right.Track(feet.IsRightPlanted, feet.RightFoot);
                }

                float shortest = math.min(left.Shortest, right.Shortest);
                Assert.That(shortest, Is.GreaterThanOrEqualTo(SHORTEST_ZIGZAG_STRIDE), "a direction change added a short extra step");
                Assert.That(left.Strides + right.Strides, Is.LessThanOrEqualTo(MOST_ZIGZAG_STEPS), "direction changes minced the gait");
            }
        }

        [Test]
        public void FallingFromAHighLedge_RaisesTheArmsUpAndOutWithTheFingersOutAndPalmsForward()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                int ground = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
                world.PlaceBlocksInBox(
                    new int3(-LEDGE_HALF_WIDTH, ground, -LEDGE_HALF_WIDTH),
                    new int3(LEDGE_HALF_WIDTH, ground + FALL_LEDGE_HEIGHT - 1, WALKING_LEDGE_Z),
                    BlockType.Stone
                );
                SimulatedRunner runner = new SimulatedRunner(world, new float3(START_HEIGHT, ground + FALL_LEDGE_HEIGHT, START_HEIGHT), IS_WALKING, this);
                int airborneFrames = -1;

                for (int frame = 0; airborneFrames < DEEP_FALL_FRAMES; frame++)
                {
                    Assert.That(frame, Is.LessThan(SETTLE_FRAMES * 4), "the body never left the ledge");
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, ref input), null);
                    bool hasLeftTheLedge = runner.IsGrounded == false && frame > FRAMES_BEFORE_RUN_UP_ENDS;

                    if (airborneFrames >= 0 || hasLeftTheLedge)
                        airborneFrames++;
                }

                foreach (float side in new[] { LEFT, RIGHT })
                {
                    float3 hand = HandFromShoulderOf(stand, side);
                    float3 palm = PalmOf(stand, side);
                    float3 fingers = FingersOf(stand, side);
                    float outward = side * hand.x;
                    float fingerRiseDegrees = math.degrees(math.asin(fingers.y));
                    Assert.That(hand.y, Is.GreaterThan(MIN_FALL_HAND_RISE), "a falling hand stayed below the shoulder");
                    Assert.That(hand.z, Is.GreaterThan(MIN_FALL_HAND_AHEAD), "a falling hand did not reach forward");
                    Assert.That(outward, Is.GreaterThan(hand.z), "a falling hand reached forward more than out to the side");
                    Assert.That(side * fingers.x, Is.GreaterThan(0f), "falling fingers did not point outward");
                    Assert.That(fingerRiseDegrees, Is.LessThan(MAX_FALL_FINGER_RISE_DEGREES), "falling fingers pointed up instead of out");
                    Assert.That(palm.z, Is.GreaterThan(MIN_FALL_PALM_FORWARD), "a falling palm did not face forward");
                }

                float shoulderTilt = math.abs(BoneInBodyOf(stand, CreatureBone.LeftUpperArm).y - BoneInBodyOf(stand, CreatureBone.RightUpperArm).y);
                Assert.That(shoulderTilt, Is.LessThan(MAX_FALL_SHOULDER_TILT), "the falling body tilted to one side");
                Assert.That(HeadDownDegreesOf(stand), Is.GreaterThan(MIN_FALL_HEAD_PITCH_DEGREES), "the falling head did not look down");
            }
        }

        [Test]
        public void JumpingInPlace_RaisesTheArmsThroughTheRise()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), IS_WALKING, this);
                float takeoffHandHeight = float.NaN;
                float topHandHeight = float.NaN;

                for (int frame = 0; float.IsNaN(topHandHeight); frame++)
                {
                    Assert.That(frame, Is.LessThan(SETTLE_FRAMES * 2), "the jump never reached its top");

                    if (frame == JUMP_FRAME)
                        runner.Jump();

                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, float2.zero, ref input), null);
                    float handHeight = HandFromShoulderOf(stand, RIGHT).y;

                    if (runner.IsGrounded == false && float.IsNaN(takeoffHandHeight))
                        takeoffHandHeight = handHeight;

                    bool isAtTheTop = float.IsNaN(takeoffHandHeight) == false && runner.VerticalSpeed <= 0f;

                    if (isAtTheTop)
                        topHandHeight = handHeight;
                }

                Assert.That(topHandHeight, Is.GreaterThan(takeoffHandHeight + MIN_JUMP_ARM_RISE), "the arms did not rise into the fall pose through the jump");
                Assert.That(topHandHeight, Is.GreaterThan(MIN_FALL_HAND_RISE), "the hands were not above the shoulders at the top of the jump");
            }
        }

        [Test]
        public void WalkingUpAStep_LeansIntoTheHop()
        {
            using (MovementTestWorld world = new MovementTestWorld())
            using (HumanoidPoseStand stand = new HumanoidPoseStand(world))
            {
                int ground = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
                world.PlaceBlocksInBox(
                    new int3(-LEDGE_HALF_WIDTH, ground, STEP_Z),
                    new int3(LEDGE_HALF_WIDTH, ground, STEP_Z + LEDGE_HALF_WIDTH),
                    BlockType.Stone
                );
                SimulatedRunner runner = new SimulatedRunner(world, new GroundPositionFinder().At(START_HEIGHT, START_HEIGHT), IS_WALKING, this);
                float deepestLean = 0f;
                bool hasSteppedUp = false;

                for (int frame = 0; frame < STEP_FRAMES; frame++)
                {
                    stand.RunFrame((uint tick, ref HumanoidPoseInput input) => runner.Step(tick, 0f, ref input), null);
                    hasSteppedUp |= stand.Pose.StepUp.IsSteppingUp;
                    deepestLean = math.max(deepestLean, math.degrees(stand.Pose.Body.Lean));
                }

                Assert.That(hasSteppedUp, Is.True, "the walk never reached the step");
                Assert.That(deepestLean, Is.GreaterThan(MIN_STEP_UP_LEAN_DEGREES), "the body rose onto the step bolt upright");
            }
        }

        private float3 HandFromShoulderOf(HumanoidPoseStand stand, float side)
        {
            CreatureBone hand = side < 0f ? CreatureBone.LeftHand : CreatureBone.RightHand;
            CreatureBone shoulder = side < 0f ? CreatureBone.LeftUpperArm : CreatureBone.RightUpperArm;

            return BoneInBodyOf(stand, hand) - BoneInBodyOf(stand, shoulder);
        }

        private float3 BoneInBodyOf(HumanoidPoseStand stand, CreatureBone bone)
        {
            return stand.RigTransform.InverseTransformPoint(stand.Pose.Rig.BoneOf(bone).position);
        }

        // At rest each palm faces the body: the left palm points along +X, the right along -X.
        private float3 PalmOf(HumanoidPoseStand stand, float side)
        {
            CreatureBone hand = side < 0f ? CreatureBone.LeftHand : CreatureBone.RightHand;
            CreatureRigView rig = stand.Pose.Rig;
            Quaternion turn = Quaternion.Inverse(stand.RigTransform.rotation) * rig.BoneOf(hand).rotation * Quaternion.Inverse(rig.RestRotationOf(hand));

            return turn * new Vector3(-side, 0f, 0f);
        }

        private float3 FingersOf(HumanoidPoseStand stand, float side)
        {
            CreatureBone hand = side < 0f ? CreatureBone.LeftHand : CreatureBone.RightHand;
            CreatureRigView rig = stand.Pose.Rig;
            Quaternion turn = Quaternion.Inverse(stand.RigTransform.rotation) * rig.BoneOf(hand).rotation * Quaternion.Inverse(rig.RestRotationOf(hand));

            return turn * Vector3.down;
        }

        private float HeadDownDegreesOf(HumanoidPoseStand stand)
        {
            CreatureRigView rig = stand.Pose.Rig;
            Quaternion turn = Quaternion.Inverse(stand.RigTransform.rotation) * rig.BoneOf(CreatureBone.Head).rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Head));
            Vector3 face = turn * Vector3.forward;

            return -math.degrees(math.asin(face.y));
        }

        private bool IsPlantedAndTurnedAway(bool isPlanted, float footYaw, float bodyYaw)
        {
            float offset = math.abs(math.degrees(math.atan2(math.sin(footYaw - bodyYaw), math.cos(footYaw - bodyYaw))));

            return isPlanted && offset > TURNED_AWAY_DEGREES;
        }

        private float YawOf(HumanoidPoseStand stand)
        {
            float3 forward = math.mul((quaternion)stand.RigTransform.rotation, math.forward());

            return math.atan2(forward.x, forward.z);
        }

        private float SidewaysOf(float3 foot, HumanoidPoseStand stand)
        {
            float3 offset = foot - (float3)stand.RigTransform.position;
            float3 right = math.mul((quaternion)stand.RigTransform.rotation, math.right());

            return math.abs(math.dot(offset, right));
        }

        private float HorizontalDistanceOf(float3 point, float3 other)
        {
            return math.distance(new float2(point.x, point.z), new float2(other.x, other.z));
        }

        private float AheadOf(float3 foot, HumanoidPoseStand stand)
        {
            float3 offset = foot - (float3)stand.RigTransform.position;
            float3 forward = math.mul((quaternion)stand.RigTransform.rotation, math.forward());

            return math.dot(offset, forward);
        }

        private sealed class StrideCounter
        {
            private bool _wasPlanted = true;
            private bool _hasPlant;
            private float3 _lastPlant;

            public int Strides { get; private set; }
            public float Shortest { get; private set; } = float.MaxValue;

            public void Track(bool isPlanted, float3 foot)
            {
                bool hasLanded = isPlanted && _wasPlanted == false;
                _wasPlanted = isPlanted;

                if (isPlanted && _hasPlant == false)
                {
                    _hasPlant = true;
                    _lastPlant = foot;

                    return;
                }

                if (hasLanded == false)
                    return;

                float stride = math.distance(new float2(foot.x, foot.z), new float2(_lastPlant.x, _lastPlant.z));
                Strides++;
                Shortest = math.min(Shortest, stride);
                _lastPlant = foot;
            }
        }

        private sealed class SimulatedRunner
        {
            private readonly MovementTestWorld _world;
            private readonly PlayerInputButtons _heldButtons;
            private readonly HumanoidGaitStandTests _tests;
            private PlayerSimulationState _state;
            private float _yaw;
            private bool _isJumpRequested;
            private bool _isInCombatMode;

            public SimulatedRunner(MovementTestWorld world, float3 feet, bool isRunning, HumanoidGaitStandTests tests)
            {
                _world = world;
                _tests = tests;
                _heldButtons = isRunning ? PlayerInputButtons.Run : PlayerInputButtons.None;
                _state = new PlayerSimulationState
                {
                    Movement = new MovementState { Position = feet, Rotation = quaternion.identity, IsGrounded = true },
                    Stats = { SwimSpeedShare = SWIM_SPEED_SHARE },
                    Stamina = { Current = FULL_STAMINA },
                };
            }

            public bool IsGrounded => _state.Movement.IsGrounded;

            public float VerticalSpeed => _state.Movement.Velocity.y;

            public void Jump()
            {
                _isJumpRequested = true;
            }

            public void HoldCombatMode()
            {
                _isInCombatMode = true;
            }

            public void Step(uint tick, float turn, ref HumanoidPoseInput input)
            {
                Step(tick, turn, _tests._forward, ref input);
            }

            public void Step(uint tick, float turn, float2 moveAxis, ref HumanoidPoseInput input)
            {
                _yaw += turn;
                InputCommand command = new InputCommand(tick, moveAxis, _yaw, 0f, _isJumpRequested, _heldButtons, PlayerInputButtons.None, byte.MinValue, 0);
                _isJumpRequested = false;

                if (_isInCombatMode)
                    _state.CombatModeUntilTick = uint.MaxValue;

                _state = _tests._playerSimulationStep.Execute(
                    _state,
                    command,
                    _tests._shape,
                    _world,
                    _world.MovementSettings,
                    new PlayerCombatContent(new DodgeDefinition())
                );

                input.RootPosition = _state.Movement.Position;
                input.RootRotation = _state.Movement.Rotation;
                input.IsGrounded = _state.Movement.IsGrounded;
                input.IsRunning = _state.Movement.IsRunning;
                input.HasOwnHeading = _isInCombatMode;
                input.Shape = _tests._shape;
                input.NeedsOwnSmoothing = true;
            }
        }
    }
}

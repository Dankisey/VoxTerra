using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Locomotion;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Shared.World;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using _Project.Code.Client.Presentation.Characters.Actions;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class StepUpFootPlacementTests
    {
        private const float ANKLE_HEIGHT = 0.125f;
        private const float HIP_HEIGHT = 0.5f;
        private const float SHOULDER_HEIGHT = 1.125f;
        private const float SHOULDER_HALF_WIDTH = 0.15625f;
        private const float ARM_REST_LENGTH = 0.5f;
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float STEP_HEIGHT = 1f;
        private const int FRAMES_PER_TICK = 2;
        private const float FRAME = 1f / (30f * FRAMES_PER_TICK);
        private const int STEP_Z = 3;
        private const int STEP_DEPTH = 12;
        private const int STEP_HALF_WIDTH = 4;
        private const int WALK_TICKS = 40;
        private const float NORMAL_SCALE = 1f;
        private const float ON_LEDGE_TOLERANCE = 0.01f;
        private const int NOT_YET = -1;

        private readonly float2 _forward = new float2(0f, 1f);

        private MovementTestWorld _world;
        private CharacterAnimationSettings _settings;
        private CharacterProportions _body;
        private FootPlacement _feet;
        private MovementBody _shape;
        private readonly CharacterAnimationSettingsFactory _characterAnimationSettingsFactory;
        private readonly CharacterProportionCalculator _characterProportionCalculator;
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly BonePlacement _bonePlacement = new BonePlacement();
        private readonly DodgePose _dodgePose = new DodgePose(footMotionMathDependency: new FootMotionMath());
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();
        public StepUpFootPlacementTests()
        {
            _characterAnimationSettingsFactory = _testComposition.Get<CharacterAnimationSettingsFactory>();
            _characterProportionCalculator = _testComposition.Get<CharacterProportionCalculator>();
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
            _settings = _characterAnimationSettingsFactory.CreateDefault();
            _feet = new FootPlacement(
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
            );
            _body = _characterProportionCalculator.From(
                1f,
                ANKLE_HEIGHT,
                HIP_HEIGHT,
                SHOULDER_HEIGHT,
                SHOULDER_HALF_WIDTH,
                ARM_REST_LENGTH,
                _settings
            );
            _shape = new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED,
                StepHeight = STEP_HEIGHT,
            };

            int bottom = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
            _world.PlaceBlocksInBox(new int3(-STEP_HALF_WIDTH, bottom, STEP_Z), new int3(STEP_HALF_WIDTH, bottom, STEP_Z + STEP_DEPTH), BlockType.Stone);
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
            Object.DestroyImmediate(_settings);
        }

        [Test]
        public void WalkingUpAStep_PutsOneFootOnTheLedgeAndThenTheOther()
        {
            float onLedge = MovementTestWorld.GROUND_HEIGHT + STEP_HEIGHT + ANKLE_HEIGHT;
            int leftOnLedgeFrame = NOT_YET;
            int rightOnLedgeFrame = NOT_YET;
            int frame = 0;

            Walk((stepping, root) =>
            {
                frame++;

                bool isLeftOnLedge = _feet.IsLeftPlanted && math.abs(_feet.LeftFoot.y - onLedge) < ON_LEDGE_TOLERANCE;
                bool isRightOnLedge = _feet.IsRightPlanted && math.abs(_feet.RightFoot.y - onLedge) < ON_LEDGE_TOLERANCE;

                if (isLeftOnLedge && leftOnLedgeFrame == NOT_YET)
                    leftOnLedgeFrame = frame;

                if (isRightOnLedge && rightOnLedgeFrame == NOT_YET)
                    rightOnLedgeFrame = frame;
            });

            Assert.That(leftOnLedgeFrame, Is.Not.EqualTo(NOT_YET), "left foot never reached ledge");
            Assert.That(rightOnLedgeFrame, Is.Not.EqualTo(NOT_YET), "right foot never reached ledge");
            Assert.That(leftOnLedgeFrame, Is.Not.EqualTo(rightOnLedgeFrame), "feet reached ledge together; a jump instead of a step");
        }

        [Test]
        public void WalkingUpAStep_NeverLooksAirborne()
        {
            int steppingFrames = 0;

            Walk((stepping, root) =>
            {
                if (stepping == false)
                    return;

                steppingFrames++;

                Assert.That(_feet.IsAirborne, Is.False, "step-up shown as flight");
            });

            Assert.That(steppingFrames, Is.GreaterThan(0), "simulation never stepped up");
        }

        [Test]
        public void WalkingUpAStep_KeepsFeetOutOfTheBlockAndBelowTheHip()
        {
            Walk((stepping, root) =>
            {
                float3 hip = root + new float3(0f, HIP_HEIGHT, 0f);

                AssertOutsideBlocks(_feet.LeftFoot, "left");
                AssertOutsideBlocks(_feet.RightFoot, "right");
                Assert.That(_feet.LeftFoot.y, Is.LessThanOrEqualTo(hip.y - _body.FootClearance + 0.001f), "left foot above pelvis");
                Assert.That(_feet.RightFoot.y, Is.LessThanOrEqualTo(hip.y - _body.FootClearance + 0.001f), "right foot above pelvis");
            });
        }

        [Test]
        public void WalkingUpAStep_AlwaysKeepsAFootOnTheGround()
        {
            float onFloor = MovementTestWorld.GROUND_HEIGHT + ANKLE_HEIGHT;
            float onLedge = onFloor + STEP_HEIGHT;
            int steppingFrames = 0;

            Walk((stepping, root) =>
            {
                if (stepping == false)
                    return;

                steppingFrames++;

                bool isLeftStanding = _feet.IsLeftPlanted && IsAtEither(_feet.LeftFoot.y, onFloor, onLedge);
                bool isRightStanding = _feet.IsRightPlanted && IsAtEither(_feet.RightFoot.y, onFloor, onLedge);

                Assert.That(isLeftStanding || isRightStanding, Is.True, "step-up frame without support: " + _feet.LeftFoot + " / " + _feet.RightFoot);
            });

            Assert.That(steppingFrames, Is.GreaterThan(0));
        }

        private void Walk(System.Action<bool, float3> afterFrame)
        {
            PlayerSimulationState state = new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
            uint tick = 100u;

            _feet.Update(state.Movement.Position, quaternion.identity, _body, true, FRAME, _world, _settings);
            StepUpSmoothing stepUp = new StepUpSmoothing(_testComposition.Get<FootMotionMath>());

            for (int index = 0; index < WALK_TICKS; index++)
            {
                tick++;
                float3 before = state.Movement.Position;
                InputCommand input = new InputCommand(tick, _forward, 0f, 0f, false);
                state = _playerSimulationStep.Execute(state, input, _shape, _world, _world.MovementSettings, new PlayerCombatContent(new DodgeDefinition()));

                for (int frame = 1; frame <= FRAMES_PER_TICK; frame++)
                {
                    float3 root = math.lerp(before, state.Movement.Position, frame / (float)FRAMES_PER_TICK);
                    stepUp.Advance(root, state.Movement.IsGrounded, NORMAL_SCALE, FRAME, _settings.Body);
                    float3 shownRoot = root - new float3(0f, stepUp.Drop, 0f);
                    bool isSteppingUp = stepUp.IsSteppingUp;

                    if (isSteppingUp)
                        _feet.UpdateSteppingUp(shownRoot, state.Movement.Rotation, _body, stepUp.Direction, FRAME, _world, _settings);
                    else
                        _feet.Update(shownRoot, state.Movement.Rotation, _body, state.Movement.IsGrounded, FRAME, _world, _settings);

                    afterFrame(isSteppingUp, shownRoot);
                }
            }
        }

        private bool IsAtEither(float height, float first, float second)
        {
            return math.abs(height - first) < ON_LEDGE_TOLERANCE || math.abs(height - second) < ON_LEDGE_TOLERANCE;
        }

        private void AssertOutsideBlocks(float3 foot, string side)
        {
            int3 cell = (int3)math.floor(foot);

            Assert.That(_world.IsSolid(cell), Is.False, side + " foot in block: " + foot);
        }
    }
}

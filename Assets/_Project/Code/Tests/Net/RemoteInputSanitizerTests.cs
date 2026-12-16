using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.PlayerSimulation;
using _Project.Code.Shared.Net.Input;
using _Project.Code.Tests.Movement;
using NUnit.Framework;
using Unity.Mathematics;
using _Project.Code.Editor.Content;

namespace _Project.Code.Tests.Net
{
    [TestFixture]
    public sealed class RemoteInputSanitizerTests
    {
        private const uint LOCAL_TICK = 12u;
        private const uint SERVER_TICK = 5000u;
        private const uint HONEST_DELAY_TICKS = 6u;
        private const uint STAGGER_TICKS_LEFT = 10u;
        private const float KNOWN_YAW = 1.3f;
        private const float KNOWN_PITCH = -0.4f;
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float FAR_PITCH = 3f;
        private const float WHOLE_TURNS = 3f;
        private const float YAW_INSIDE_ONE_TURN = 0.5f;
        private const float TOLERANCE = 1e-4f;

        private readonly float3 _knownCameraPosition = new float3(1f, 2f, 3f);
        private readonly float3 _knownAimPoint = new float3(4f, 5f, 6f);
        private readonly LookAngleLimiter _lookAngleLimiter = new LookAngleLimiter();
        private readonly PlayerSimulationStep _playerSimulationStep;
        private readonly AuthoringComposition _testComposition = new AuthoringComposition();

        private MovementTestWorld _world;

        public RemoteInputSanitizerTests()
        {
            _playerSimulationStep = _testComposition.Get<PlayerSimulationStep>();
        }

        public enum FloatField
        {
            MoveAxisX,
            MoveAxisY,
            Yaw,
            Pitch,
            CameraPositionX,
            CameraPositionY,
            CameraPositionZ,
            AimPointX,
            AimPointY,
            AimPointZ
        }

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [TearDown]
        public void TearDown()
        {
            _world.Dispose();
        }

        [Test]
        public void HonestCommands_PassUnchanged()
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            uint firstClaim = SERVER_TICK - HONEST_DELAY_TICKS;

            for (uint step = 0u; step < HONEST_DELAY_TICKS; step++)
            {
                InputCommand honest = Command(firstClaim + step);
                InputCommand sanitized = sanitizer.Sanitize(honest, KnownLook(), SERVER_TICK + step);

                Assert.That(InputCommandSerializer.CompareInputCommand(sanitized, honest), Is.True);
            }
        }

        [Test]
        public void FarFutureStaggerClaim_DoesNotEndTheStaggerEarly()
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            PlayerSimulationState staggered = StaggeredUntil(SERVER_TICK + STAGGER_TICKS_LEFT);
            InputCommand cheating = Command(SERVER_TICK + STAGGER_TICKS_LEFT * STAGGER_TICKS_LEFT);

            InputCommand sanitized = sanitizer.Sanitize(cheating, KnownLook(), SERVER_TICK);
            PlayerSimulationState result = Execute(staggered, sanitized);

            Assert.That(sanitized.ClaimedTick, Is.EqualTo(SERVER_TICK));
            Assert.That(result.Combat.Action.PhaseIndex, Is.EqualTo((byte)CombatActionPhase.Stagger));
        }

        [TestCase(FloatField.MoveAxisX, float.NaN)]
        [TestCase(FloatField.MoveAxisY, float.PositiveInfinity)]
        [TestCase(FloatField.Yaw, float.NaN)]
        [TestCase(FloatField.Yaw, float.NegativeInfinity)]
        [TestCase(FloatField.Pitch, float.NaN)]
        [TestCase(FloatField.Pitch, float.PositiveInfinity)]
        [TestCase(FloatField.CameraPositionX, float.NaN)]
        [TestCase(FloatField.CameraPositionY, float.PositiveInfinity)]
        [TestCase(FloatField.CameraPositionZ, float.NaN)]
        [TestCase(FloatField.AimPointX, float.NegativeInfinity)]
        [TestCase(FloatField.AimPointY, float.NaN)]
        [TestCase(FloatField.AimPointZ, float.PositiveInfinity)]
        public void NonFiniteField_LeavesTheCommandAndTheStateFinite(FloatField field, float badValue)
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            InputCommand broken = WithValue(Command(SERVER_TICK), field, badValue);

            InputCommand sanitized = sanitizer.Sanitize(broken, KnownLook(), SERVER_TICK);
            PlayerSimulationState result = Execute(StandingState(), sanitized);

            Assert.That(IsFinite(sanitized), Is.True);
            Assert.That(math.all(math.isfinite(result.Movement.Position)), Is.True);
            Assert.That(math.all(math.isfinite(result.Movement.Velocity)), Is.True);
            Assert.That(math.isfinite(result.Movement.Yaw), Is.True);
        }

        [Test]
        public void NonFiniteLook_TakesTheLastKnownLook()
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            InputCommand broken = Command(SERVER_TICK);
            broken.Yaw = float.NaN;
            broken.Pitch = float.NaN;
            broken.CameraPosition = new float3(float.NaN, 0f, 0f);
            broken.AimPoint = new float3(0f, float.PositiveInfinity, 0f);

            InputCommand sanitized = sanitizer.Sanitize(broken, KnownLook(), SERVER_TICK);

            Assert.That(sanitized.Yaw, Is.EqualTo(KNOWN_YAW));
            Assert.That(sanitized.Pitch, Is.EqualTo(KNOWN_PITCH));
            Assert.That(sanitized.CameraPosition, Is.EqualTo(_knownCameraPosition));
            Assert.That(sanitized.AimPoint, Is.EqualTo(_knownAimPoint));
        }

        [Test]
        public void MoveAxisOutsideTheKeyRange_BecomesNoMove()
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            InputCommand fast = Command(SERVER_TICK);
            fast.MoveAxis = new float2(0f, SPEED);

            InputCommand sanitized = sanitizer.Sanitize(fast, KnownLook(), SERVER_TICK);

            Assert.That(sanitized.MoveAxis, Is.EqualTo(float2.zero));
        }

        [Test]
        public void DiagonalKeyMove_PassesUnchanged()
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            InputCommand diagonal = Command(SERVER_TICK);
            diagonal.MoveAxis = new float2(1f, 1f);

            InputCommand sanitized = sanitizer.Sanitize(diagonal, KnownLook(), SERVER_TICK);

            Assert.That(sanitized.MoveAxis, Is.EqualTo(diagonal.MoveAxis));
        }

        [TestCase(FAR_PITCH)]
        [TestCase(-FAR_PITCH)]
        public void PitchOutsideTheLimit_IsClamped(float pitch)
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            InputCommand command = Command(SERVER_TICK);
            command.Pitch = pitch;
            float expected = pitch > 0f
                ? math.radians(LookAngleLimiter.MAX_PITCH_DEGREES)
                : math.radians(LookAngleLimiter.MIN_PITCH_DEGREES);

            InputCommand sanitized = sanitizer.Sanitize(command, KnownLook(), SERVER_TICK);

            Assert.That(sanitized.Pitch, Is.EqualTo(expected));
        }

        [TestCase(WHOLE_TURNS)]
        [TestCase(-WHOLE_TURNS)]
        public void YawOutsideOneTurn_IsWrapped(float turns)
        {
            RemoteInputSanitizer sanitizer = CreateSanitizer();
            InputCommand command = Command(SERVER_TICK);
            command.Yaw = YAW_INSIDE_ONE_TURN + turns * 2f * math.PI;

            InputCommand sanitized = sanitizer.Sanitize(command, KnownLook(), SERVER_TICK);

            Assert.That(sanitized.Yaw, Is.EqualTo(YAW_INSIDE_ONE_TURN).Within(TOLERANCE));
        }

        [Test]
        public void WrappedYaw_WrapsToTheSameValueAgain()
        {
            float wrapped = _lookAngleLimiter.WrapYaw(YAW_INSIDE_ONE_TURN + WHOLE_TURNS * 2f * math.PI);

            Assert.That(_lookAngleLimiter.WrapYaw(wrapped), Is.EqualTo(wrapped));
        }

        private RemoteInputSanitizer CreateSanitizer()
        {
            return new RemoteInputSanitizer(_lookAngleLimiter);
        }

        private InputCommand Command(uint claimedTick)
        {
            return new InputCommand(
                LOCAL_TICK,
                new float2(0f, 1f),
                KNOWN_YAW,
                KNOWN_PITCH,
                false,
                PlayerInputButtons.None,
                PlayerInputButtons.None,
                byte.MinValue,
                0,
                claimedTick,
                _knownCameraPosition,
                _knownAimPoint
            );
        }

        private InputCommand KnownLook()
        {
            return Command(SERVER_TICK);
        }

        private InputCommand WithValue(InputCommand command, FloatField field, float value)
        {
            switch (field)
            {
                case FloatField.MoveAxisX:
                    command.MoveAxis.x = value;
                    break;

                case FloatField.MoveAxisY:
                    command.MoveAxis.y = value;
                    break;

                case FloatField.Yaw:
                    command.Yaw = value;
                    break;

                case FloatField.Pitch:
                    command.Pitch = value;
                    break;

                case FloatField.CameraPositionX:
                    command.CameraPosition.x = value;
                    break;

                case FloatField.CameraPositionY:
                    command.CameraPosition.y = value;
                    break;

                case FloatField.CameraPositionZ:
                    command.CameraPosition.z = value;
                    break;

                case FloatField.AimPointX:
                    command.AimPoint.x = value;
                    break;

                case FloatField.AimPointY:
                    command.AimPoint.y = value;
                    break;

                case FloatField.AimPointZ:
                    command.AimPoint.z = value;
                    break;
            }

            return command;
        }

        private bool IsFinite(InputCommand command)
        {
            bool isMoveFinite = math.all(math.isfinite(command.MoveAxis));
            bool isLookFinite = math.isfinite(command.Yaw) && math.isfinite(command.Pitch);
            bool isCameraFinite = math.all(math.isfinite(command.CameraPosition));
            bool isAimFinite = math.all(math.isfinite(command.AimPoint));

            return isMoveFinite && isLookFinite && isCameraFinite && isAimFinite;
        }

        private PlayerSimulationState Execute(PlayerSimulationState state, InputCommand input)
        {
            return _playerSimulationStep.Execute(
                state,
                input,
                Body(),
                _world,
                _world.MovementSettings,
                new PlayerCombatContent(new DodgeDefinition())
            );
        }

        private PlayerSimulationState StandingState()
        {
            return new PlayerSimulationState
            {
                Movement = new MovementState
                {
                    Position = new GroundPositionFinder().At(0.5f, 0.5f),
                    Rotation = quaternion.identity,
                    IsGrounded = true
                }
            };
        }

        private PlayerSimulationState StaggeredUntil(uint staggerEndTick)
        {
            PlayerSimulationState state = StandingState();
            state.Combat.Action = new CombatActionState
            {
                PhaseIndex = (byte)CombatActionPhase.Stagger,
                PhaseEndsAtTick = staggerEndTick
            };

            return state;
        }

        private MovementBody Body()
        {
            return new MovementBody
            {
                Radius = MovementTestWorld.CHARACTER_RADIUS,
                Height = MovementTestWorld.CHARACTER_HEIGHT,
                Speed = SPEED,
                JumpSpeed = JUMP_SPEED
            };
        }
    }
}

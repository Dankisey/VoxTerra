using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.Gameplay.Features.Movement;
using NUnit.Framework;
using Unity.Mathematics;

namespace _Project.Code.Tests.Movement
{
    [TestFixture]
    public sealed class MovementSystemsTests
    {
        private const float SPEED = 6f;
        private const float JUMP_SPEED = 9f;
        private const float TOLERANCE = 0.0001f;

        private MovementTestWorld _world;

        [SetUp]
        public void SetUp()
        {
            _world = new MovementTestWorld();
        }

        [Test]
        public void Gravity_WhenAirborne_AccumulatesFallSpeed()
        {
            GameEntity character = _world.CreateCharacter(new float3(0f, 10f, 0f), SPEED, JUMP_SPEED, isGrounded: false);

            _world.RunTicks(1);

            float expected = MovementConstants.GRAVITY * SimulationTime.TICK_DELTA;
            Assert.That(character.velocity.Value.y, Is.EqualTo(expected).Within(TOLERANCE));
        }

        [Test]
        public void Gravity_WhenGrounded_LeavesVerticalSpeedAtZero()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(10);

            Assert.That(character.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(character.isGrounded, Is.True);
        }

        [Test]
        public void Jump_FromGround_LiftsCharacterAndClearsGroundedFlag()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);

            Assert.That(character.isGrounded, Is.False);
            Assert.That(character.position.Value.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Jump_WhileAirborne_IsIgnored()
        {
            GameEntity character = _world.CreateCharacter(new float3(0f, 10f, 0f), SPEED, JUMP_SPEED, isGrounded: false);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);

            float expected = MovementConstants.GRAVITY * SimulationTime.TICK_DELTA;
            Assert.That(character.velocity.Value.y, Is.EqualTo(expected).Within(TOLERANCE));
        }

        [Test]
        public void Landing_ClampsToGroundAndStopsFalling()
        {
            GameEntity character = _world.CreateCharacter(new float3(0f, 0.05f, 0f), SPEED, JUMP_SPEED, isGrounded: false);

            _world.RunTicks(5);

            Assert.That(character.position.Value.y, Is.EqualTo(MovementConstants.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(character.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(character.isGrounded, Is.True);
        }

        [Test]
        public void Jump_ReturnsToGroundAndStaysThere()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);
            _world.SetInput(character, float2.zero, isJumpRequested: false);
            _world.RunTicks(SimulationTime.TICK_RATE * 2);

            Assert.That(character.isGrounded, Is.True);
            Assert.That(character.position.Value.y, Is.EqualTo(MovementConstants.GROUND_HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void MoveDirection_LongerThanUnit_IsClampedByTheSimulation()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, new float2(100f, 100f), isJumpRequested: false);

            _world.RunTicks(1);

            Assert.That(math.length(character.direction.Value), Is.EqualTo(1f).Within(TOLERANCE));
        }

        [Test]
        public void Movement_AdvancesBySpeedPerTick()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, new float2(0f, 1f), isJumpRequested: false);

            _world.RunTicks(SimulationTime.TICK_RATE);

            float expected = SPEED * SimulationTime.TICK_DELTA * SimulationTime.TICK_RATE;
            Assert.That(character.position.Value.z, Is.EqualTo(expected).Within(TOLERANCE));
            Assert.That(character.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
        }

        [Test]
        public void JumpRequest_IsClearedAtTheEndOfTheTick()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);

            Assert.That(character.isJumpRequest, Is.False);
        }

        [Test]
        public void MoveAxis_IsRotatedByLookDirection()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            // Игрок смотрит на девяносто градусов вправо и жмёт «вперёд»:
            // в мире это должно стать движением вдоль оси X.
            _world.SetInput(character, new float2(0f, 1f), isJumpRequested: false, yaw: math.radians(90f));

            _world.RunTicks(SimulationTime.TICK_RATE);

            float expected = SPEED * SimulationTime.TICK_DELTA * SimulationTime.TICK_RATE;
            Assert.That(character.position.Value.x, Is.EqualTo(expected).Within(0.001f));
            Assert.That(character.position.Value.z, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void Rotation_TurnsTowardsMoveDirection()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, new float2(1f, 0f), isJumpRequested: false);

            _world.RunTicks(SimulationTime.TICK_RATE);

            float3 forward = math.mul(character.rotation.Value, math.forward());
            Assert.That(forward.x, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void Overlap_PushesBothCapsulesApartSymmetrically()
        {
            const float START_DISTANCE = 0.4f;

            GameEntity left = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity right = _world.CreateCharacter(new float3(START_DISTANCE, 0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(1);

            float minDistance = MovementTestWorld.CHARACTER_RADIUS * 2f;
            float distance = right.position.Value.x - left.position.Value.x;
            float center = (left.position.Value.x + right.position.Value.x) * 0.5f;

            Assert.That(distance, Is.EqualTo(minDistance).Within(0.001f));
            Assert.That(center, Is.EqualTo(START_DISTANCE * 0.5f).Within(0.001f));
        }

        [Test]
        public void Overlap_WhenCapsulesDoNotMeetVertically_IsIgnored()
        {
            GameEntity lower = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity upper = _world.CreateCharacter(
                new float3(0f, MovementTestWorld.CHARACTER_HEIGHT * 2f, 0f),
                SPEED,
                JUMP_SPEED,
                isGrounded: true);

            _world.RunTicks(1);

            Assert.That(lower.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(upper.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
        }

        [Test]
        public void Overlap_WhenCapsulesTouchExactly_LeavesThemStill()
        {
            float touchingDistance = MovementTestWorld.CHARACTER_RADIUS * 2f;

            GameEntity left = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity right = _world.CreateCharacter(new float3(touchingDistance, 0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(SimulationTime.TICK_RATE);

            Assert.That(left.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(right.position.Value.x, Is.EqualTo(touchingDistance).Within(TOLERANCE));
        }

        [Test]
        public void Overlap_ResolutionDoesNotDependOnEntityCreationOrder()
        {
            const float START_DISTANCE = 0.4f;

            MovementTestWorld reversedWorld = new MovementTestWorld();
            GameEntity firstCreated = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity secondCreated = _world.CreateCharacter(new float3(START_DISTANCE, 0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            // В другом мире те же две капсулы создаются в обратном порядке: сначала правая.
            GameEntity reversedRight = reversedWorld.CreateCharacter(new float3(START_DISTANCE, 0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity reversedLeft = reversedWorld.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(1);
            reversedWorld.RunTicks(1);

            Assert.That(reversedLeft.position.Value.x, Is.EqualTo(firstCreated.position.Value.x).Within(TOLERANCE));
            Assert.That(reversedRight.position.Value.x, Is.EqualTo(secondCreated.position.Value.x).Within(TOLERANCE));
        }

        [Test]
        public void Grounded_WhenStandingStill_KeepsVerticalSpeedAtZero()
        {
            GameEntity character = _world.CreateCharacter(float3.zero, SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(SimulationTime.TICK_RATE * 5);

            Assert.That(character.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(character.position.Value.y, Is.EqualTo(MovementConstants.GROUND_HEIGHT).Within(TOLERANCE));
        }
    }
}

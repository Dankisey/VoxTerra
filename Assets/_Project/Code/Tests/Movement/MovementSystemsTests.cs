using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CharacterCapabilities.Systems;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Movement.Systems;
using _Project.Code.Shared.EntitasCore;
using _Project.Code.Shared.World;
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

        /// <summary>На сколько метров над полом появляется персонаж в тестах падения.</summary>
        private static readonly float3 AIRBORNE_HEIGHT = new float3(0f, 10f, 0f);

        /// <summary>Зазор до пола, с которого персонаж успевает приземлиться за несколько тиков.</summary>
        private static readonly float3 LANDING_GAP = new float3(0f, 0.05f, 0f);

        /// <summary>Нижний и верхний блок стен в тестах: ровно на высоте персонажа.</summary>
        private const int WALL_BOTTOM = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;
        private const int WALL_TOP = WALL_BOTTOM + 1;

        /// <summary>Центр блока по горизонтали. Персонаж шириной 0.8 помещается в блок только отсюда.</summary>
        private const float BLOCK_CENTER = 0.5f;

        private MovementTestWorld _world;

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
        public void Gravity_WhenAirborne_AccumulatesFallSpeed()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f) + AIRBORNE_HEIGHT, SPEED, JUMP_SPEED, isGrounded: false);

            _world.RunTicks(1);

            float expected = _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(character.velocity.Value.y, Is.EqualTo(expected).Within(TOLERANCE));
        }

        /// <remarks>
        /// Сущность без тела персонажа движение не трогает вовсе. Правило появилось после
        /// живой ошибки: у стрелы есть скорость и нет опоры, поэтому она попадала в группу
        /// гравитации движения и получала второе ускорение поверх своего собственного
        /// из <c>ProjectileDefinition</c>. Падала она от этого вдвое быстрее и втыкалась
        /// в землю задолго до цели, а стрелок видел ровно летящую предсказанную стрелу
        /// и не понимал, почему урона нет.
        /// </remarks>
        [Test]
        public void Gravity_WhenEntityHasNoCharacterBody_LeavesVelocityAlone()
        {
            GameEntity projectile = _world.Game.CreateEntity();
            projectile.AddPosition(MovementTestWorld.GroundPosition(0f, 0f) + AIRBORNE_HEIGHT);
            projectile.AddVelocity(new float3(0f, 0f, 30f));

            _world.RunTicks(3);

            Assert.That(projectile.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(projectile.velocity.Value.z, Is.EqualTo(30f).Within(TOLERANCE));
        }

        [Test]
        public void Gravity_WhenGrounded_LeavesVerticalSpeedAtZero()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(10);

            Assert.That(character.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(character.isGrounded, Is.True);
        }

        [Test]
        public void Jump_FromGround_LiftsCharacterAndClearsGroundedFlag()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);

            Assert.That(character.isGrounded, Is.False);
            Assert.That(character.position.Value.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Jump_WhileAirborne_IsIgnored()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f) + AIRBORNE_HEIGHT, SPEED, JUMP_SPEED, isGrounded: false);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);

            float expected = _world.MovementSettings.Gravity * SimulationTime.TICK_DELTA;
            Assert.That(character.velocity.Value.y, Is.EqualTo(expected).Within(TOLERANCE));
        }

        [Test]
        public void Landing_ClampsToGroundAndStopsFalling()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f) + LANDING_GAP, SPEED, JUMP_SPEED, isGrounded: false);

            _world.RunTicks(5);

            Assert.That(character.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(character.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(character.isGrounded, Is.True);
        }

        [Test]
        public void Jump_ReturnsToGroundAndStaysThere()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);
            _world.SetInput(character, float2.zero, isJumpRequested: false);
            _world.RunTicks(SimulationTime.TICK_RATE * 2);

            Assert.That(character.isGrounded, Is.True);
            Assert.That(character.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void MoveDirection_LongerThanUnit_IsClampedByTheSimulation()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, new float2(100f, 100f), isJumpRequested: false);

            _world.RunTicks(1);

            Assert.That(math.length(character.direction.Value), Is.EqualTo(1f).Within(TOLERANCE));
        }

        [Test]
        public void Movement_AdvancesBySpeedPerTick()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, new float2(0f, 1f), isJumpRequested: false);

            _world.RunTicks(SimulationTime.TICK_RATE);

            float expected = SPEED * SimulationTime.TICK_DELTA * SimulationTime.TICK_RATE;
            Assert.That(character.position.Value.z, Is.EqualTo(expected).Within(TOLERANCE));
            Assert.That(character.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
        }

        [TestCase(false, CombatActionPhase.Neutral)]
        [TestCase(true, CombatActionPhase.Stagger)]
        public void BlockedJumpSelfRequest_IsConsumedAndCannotFireAfterTheGateReopens(
            bool isGrounded,
            CombatActionPhase phase
        )
        {
            const uint STAGGER_START_TICK = 10u;
            const int STAGGER_TICKS = 10;

            GameEntity character = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(0f, 0f),
                SPEED,
                JUMP_SPEED,
                isGrounded
            );
            CombatActionState action = phase == CombatActionPhase.Stagger
                ? CombatActionStateMachine.Staggered(CombatActionStateMachine.Idle, STAGGER_START_TICK, STAGGER_TICKS)
                : CombatActionStateMachine.Idle;
            character.AddCombatActionState(action);
            character.isJumpSelfRequest = true;
            ResolveCharacterCapabilitiesSystem capabilities = new ResolveCharacterCapabilitiesSystem(_world.Contexts);
            ApplyJumpSystem jump = new ApplyJumpSystem(_world.Contexts);

            capabilities.Execute();
            jump.Execute();

            Assert.That(character.isJumpSelfRequest, Is.False);
            Assert.That(character.velocity.Value.y, Is.EqualTo(0f));

            character.ReplaceCombatActionState(CombatActionStateMachine.Idle);
            character.isGrounded = true;
            capabilities.Execute();
            jump.Execute();

            Assert.That(character.isGrounded, Is.True);
            Assert.That(character.velocity.Value.y, Is.EqualTo(0f), "старый запрос сработал после снятия запрета");
        }

        [Test]
        public void Stagger_StopsVoluntaryMovementAndJumpInTheEcsPipeline()
        {
            const uint STAGGER_START_TICK = 10u;
            const int STAGGER_TICKS = 10;

            GameEntity character = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(0f, 0f),
                SPEED,
                JUMP_SPEED,
                isGrounded: true
            );
            character.AddCombatActionState(
                CombatActionStateMachine.Staggered(CombatActionStateMachine.Idle, STAGGER_START_TICK, STAGGER_TICKS)
            );
            character.ReplaceVelocity(new float3(SPEED, 0f, SPEED));
            float3 positionBefore = character.position.Value;
            _world.SetInput(character, new float2(1f, 1f), isJumpRequested: true);

            _world.RunTicks(1);

            Assert.That(character.position.Value, Is.EqualTo(positionBefore));
            Assert.That(character.velocity.Value, Is.EqualTo(float3.zero));
            Assert.That(character.isGrounded, Is.True);
            Assert.That(character.isJumpSelfRequest, Is.False);
        }

        [Test]
        public void DeadMob_FreezesItsAirborneBodyDespiteVelocityAndInput()
        {
            GameEntity mob = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(0f, 0f) + AIRBORNE_HEIGHT,
                SPEED,
                JUMP_SPEED,
                isGrounded: false
            );
            mob.isMob = true;
            mob.isDead = true;
            mob.ReplaceVelocity(new float3(SPEED, -JUMP_SPEED, SPEED));
            float3 positionBefore = mob.position.Value;
            _world.SetInput(mob, new float2(1f, 1f), isJumpRequested: true);

            _world.RunTicks(3);

            Assert.That(mob.position.Value, Is.EqualTo(positionBefore));
            Assert.That(mob.isAlive, Is.False);
            Assert.That(mob.isCanMove, Is.False);
            Assert.That(mob.isCanJump, Is.False);
            Assert.That(mob.isJumpSelfRequest, Is.False);
        }

        [Test]
        public void JumpSelfRequest_IsConsumedByApplyJump()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, float2.zero, isJumpRequested: true);

            _world.RunTicks(1);

            Assert.That(character.isJumpSelfRequest, Is.False);
        }

        [Test]
        public void MoveAxis_IsRotatedByLookDirection()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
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
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            _world.SetInput(character, new float2(1f, 0f), isJumpRequested: false);

            _world.RunTicks(SimulationTime.TICK_RATE);

            float3 forward = math.mul(character.rotation.Value, math.forward());
            Assert.That(forward.x, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void Overlap_PushesBothCapsulesApartSymmetrically()
        {
            const float START_DISTANCE = 0.4f;

            GameEntity left = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity right = _world.CreateCharacter(MovementTestWorld.GroundPosition(START_DISTANCE, 0f), SPEED, JUMP_SPEED, isGrounded: true);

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
            GameEntity lower = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity upper = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(0f, 0f) + new float3(0f, MovementTestWorld.CHARACTER_HEIGHT * 2f, 0f),
                SPEED,
                JUMP_SPEED,
                isGrounded: true
            );

            _world.RunTicks(1);

            Assert.That(lower.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(upper.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
        }

        [Test]
        public void Overlap_WhenCapsulesTouchExactly_LeavesThemStill()
        {
            float touchingDistance = MovementTestWorld.CHARACTER_RADIUS * 2f;

            GameEntity left = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity right = _world.CreateCharacter(MovementTestWorld.GroundPosition(touchingDistance, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(SimulationTime.TICK_RATE);

            Assert.That(left.position.Value.x, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(right.position.Value.x, Is.EqualTo(touchingDistance).Within(TOLERANCE));
        }

        [Test]
        public void Overlap_ResolutionDoesNotDependOnEntityCreationOrder()
        {
            const float START_DISTANCE = 0.4f;

            using MovementTestWorld reversedWorld = new MovementTestWorld();
            GameEntity firstCreated = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity secondCreated = _world.CreateCharacter(MovementTestWorld.GroundPosition(START_DISTANCE, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            // В другом мире те же две капсулы создаются в обратном порядке: сначала правая.
            GameEntity reversedRight = reversedWorld.CreateCharacter(MovementTestWorld.GroundPosition(START_DISTANCE, 0f), SPEED, JUMP_SPEED, isGrounded: true);
            GameEntity reversedLeft = reversedWorld.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(1);
            reversedWorld.RunTicks(1);

            Assert.That(reversedLeft.position.Value.x, Is.EqualTo(firstCreated.position.Value.x).Within(TOLERANCE));
            Assert.That(reversedRight.position.Value.x, Is.EqualTo(secondCreated.position.Value.x).Within(TOLERANCE));
        }

        [Test]
        public void Grounded_WhenStandingStill_KeepsVerticalSpeedAtZero()
        {
            GameEntity character = _world.CreateCharacter(MovementTestWorld.GroundPosition(0f, 0f), SPEED, JUMP_SPEED, isGrounded: true);

            _world.RunTicks(SimulationTime.TICK_RATE * 5);

            Assert.That(character.velocity.Value.y, Is.EqualTo(0f).Within(TOLERANCE));
            Assert.That(character.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
        }

        [Test]
        public void Fall_AtTerminalSpeed_DoesNotPassThroughFloor()
        {
            const int FALL_TICKS = 20;
            const float FALL_START_HEIGHT = 18f;

            GameEntity character = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(BLOCK_CENTER, BLOCK_CENTER) + new float3(0f, FALL_START_HEIGHT, 0f),
                SPEED,
                JUMP_SPEED,
                isGrounded: false
            );

            character.ReplaceVelocity(new float3(0f, _world.MovementSettings.MaxFallSpeed, 0f));

            for (int tick = 0; tick < FALL_TICKS; tick++)
            {
                _world.RunTicks(1);

                Assert.That(
                    character.position.Value.y,
                    Is.GreaterThanOrEqualTo(MovementTestWorld.GROUND_HEIGHT - TOLERANCE),
                    "Персонаж провалился сквозь пол на тике " + tick
                );
            }

            Assert.That(character.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(character.isGrounded, Is.True);
        }

        [Test]
        public void Movement_AlongWall_SlidesInsteadOfStopping()
        {
            const int WALL_X = 2;
            const float MIN_TRAVELLED_DISTANCE = 3f;

            _world.PlaceWall(new int3(WALL_X, WALL_BOTTOM, -4), new int3(WALL_X, WALL_TOP, 8), BlockType.Stone);

            GameEntity character = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(BLOCK_CENTER, BLOCK_CENTER),
                SPEED,
                JUMP_SPEED,
                isGrounded: true
            );

            _world.SetInput(character, new float2(1f, 1f), isJumpRequested: false);
            _world.RunTicks(SimulationTime.TICK_RATE);

            Assert.That(
                character.position.Value.x,
                Is.EqualTo(WALL_X - MovementTestWorld.CHARACTER_RADIUS).Within(0.001f)
            );
            Assert.That(character.position.Value.z, Is.GreaterThan(MIN_TRAVELLED_DISTANCE));
        }

        [Test]
        public void Movement_ThroughGapOneBlockWide_Passes()
        {
            const int WALL_Z = 2;

            _world.PlaceWall(new int3(-4, WALL_BOTTOM, WALL_Z), new int3(-1, WALL_TOP, WALL_Z), BlockType.Stone);
            _world.PlaceWall(new int3(1, WALL_BOTTOM, WALL_Z), new int3(4, WALL_TOP, WALL_Z), BlockType.Stone);

            GameEntity character = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(BLOCK_CENTER, BLOCK_CENTER),
                SPEED,
                JUMP_SPEED,
                isGrounded: true
            );

            _world.SetInput(character, new float2(0f, 1f), isJumpRequested: false);
            _world.RunTicks(SimulationTime.TICK_RATE);

            Assert.That(character.position.Value.z, Is.GreaterThan(WALL_Z + 1));
        }

        [Test]
        public void Movement_IntoSolidWall_IsStopped()
        {
            const int WALL_Z = 2;

            _world.PlaceWall(new int3(-4, WALL_BOTTOM, WALL_Z), new int3(4, WALL_TOP, WALL_Z), BlockType.Stone);

            GameEntity character = _world.CreateCharacter(
                MovementTestWorld.GroundPosition(BLOCK_CENTER, BLOCK_CENTER),
                SPEED,
                JUMP_SPEED,
                isGrounded: true
            );

            _world.SetInput(character, new float2(0f, 1f), isJumpRequested: false);
            _world.RunTicks(SimulationTime.TICK_RATE);

            Assert.That(
                character.position.Value.z,
                Is.EqualTo(WALL_Z - MovementTestWorld.CHARACTER_RADIUS).Within(0.001f)
            );
        }

        [Test]
        public void StepOffLedge_LandsOnBlockTopWithoutSinkingOrHovering()
        {
            const int LEDGE_HEIGHT = MovementTestWorld.FLAT_SURFACE_HEIGHT + 1;

            _world.PlaceWall(new int3(0, LEDGE_HEIGHT, 0), new int3(0, LEDGE_HEIGHT, 0), BlockType.Stone);

            GameEntity character = _world.CreateCharacter(
                new float3(BLOCK_CENTER, LEDGE_HEIGHT + 1, BLOCK_CENTER),
                SPEED,
                JUMP_SPEED,
                isGrounded: true
            );

            _world.SetInput(character, new float2(1f, 0f), isJumpRequested: false);
            _world.RunTicks(SimulationTime.TICK_RATE);

            Assert.That(character.position.Value.y, Is.EqualTo(MovementTestWorld.GROUND_HEIGHT).Within(TOLERANCE));
            Assert.That(character.isGrounded, Is.True);
        }
    }
}
